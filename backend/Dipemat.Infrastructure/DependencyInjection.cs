using Dipemat.Infrastructure.Modules;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dipemat.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);

        // Explicit and ordered: no assembly scanning. Add new modules here.
        IModule[] modules =
        [
            new PersistenceModule(),
        ];

        foreach (var module in modules)
        {
            module.Register(services, configuration);
        }

        return services;
    }
}
