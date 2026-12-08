namespace Dipemat.Tests.Fixtures;

internal static class RepositoryPaths
{
    /// <summary>The backend folder, found by walking up from the test output directory.</summary>
    public static string Backend { get; } = FindBackend();

    private static string FindBackend()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Dipemat.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Dipemat.slnx not found above the test output directory.");
    }
}
