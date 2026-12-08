using System.Reflection;
using System.Xml.Linq;
using Dipemat.Tests.Fixtures;

namespace Dipemat.Tests.Architecture;

/// <summary>
/// Both checks are needed: the compiled assembly shows what the code uses, the project file
/// shows what is declared, even when nothing uses it yet.
/// </summary>
public class LayerDependencyTests
{
    private static readonly string[] ForbiddenInCore =
    [
        "Dipemat.Api",
        "Dipemat.Worker",
        "Dipemat.Infrastructure",
        "Npgsql",
        "Pomelo",
        "Microsoft.EntityFrameworkCore.Cosmos",
        "Microsoft.EntityFrameworkCore.InMemory",
        "Microsoft.EntityFrameworkCore.Relational",
        "Microsoft.EntityFrameworkCore.SqlServer",
        "Microsoft.EntityFrameworkCore.Sqlite",
        "Microsoft.AspNetCore",
    ];

    [Fact]
    public void Domain_project_declares_no_dependency()
    {
        Assert.Empty(Declared("Dipemat.Domain").Select(d => d.ToString()));
    }

    [Fact]
    public void Domain_assembly_uses_only_the_base_library()
    {
        var offending = Used("Dipemat.Domain")
            .Where(name => !name.StartsWith("System.", StringComparison.Ordinal) && name != "netstandard");

        Assert.Empty(offending);
    }

    [Fact]
    public void Core_project_declares_no_forbidden_dependency()
    {
        var offending = Declared("Dipemat.Core")
            .Where(d => d.Kind switch
            {
                "ProjectReference" => d.Name != "Dipemat.Domain",
                "PackageReference" => IsForbiddenInCore(d.Name),
                // A framework reference or another SDK would bring in ASP.NET Core.
                "FrameworkReference" => true,
                "Sdk" => d.Name != "Microsoft.NET.Sdk",
                _ => true,
            })
            .Where(d => d is not { Kind: "Sdk", Name: "Microsoft.NET.Sdk" })
            .Select(d => d.ToString());

        Assert.Empty(offending);
    }

    [Fact]
    public void Core_assembly_uses_no_forbidden_assembly()
    {
        var offending = Used("Dipemat.Core").Where(IsForbiddenInCore).ToList();

        Assert.Empty(offending);
    }

    private static bool IsForbiddenInCore(string name) =>
        ForbiddenInCore.Any(prefix =>
            name.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || name.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> Used(string assembly) =>
        Assembly.Load(assembly).GetReferencedAssemblies().Select(reference => reference.Name!);

    private static List<Dependency> Declared(string project)
    {
        var file = Path.Combine(RepositoryPaths.Backend, project, project + ".csproj");
        var root = XDocument.Load(file).Root!;

        var dependencies = root.Descendants()
            .Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference" or "FrameworkReference" or "Reference")
            .Select(e =>
            {
                var include = (string)e.Attribute("Include")!;
                var name = e.Name.LocalName == "ProjectReference"
                    ? Path.GetFileNameWithoutExtension(include.Replace('\\', '/'))
                    : include;
                return new Dependency(e.Name.LocalName, name);
            })
            .ToList();

        var sdk = (string)root.Attribute("Sdk")!;

        // The Domain may only use the plain SDK, which then does not count as a dependency.
        if (project != "Dipemat.Domain" || sdk != "Microsoft.NET.Sdk")
        {
            dependencies.Add(new Dependency("Sdk", sdk));
        }

        return dependencies;
    }

    private sealed record Dependency(string Kind, string Name)
    {
        public override string ToString() => $"{Kind} {Name}";
    }
}
