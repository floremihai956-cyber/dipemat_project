using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dipemat.Infrastructure.Modules;

public interface IModule
{
    void Register(IServiceCollection services, IConfiguration configuration);
}
