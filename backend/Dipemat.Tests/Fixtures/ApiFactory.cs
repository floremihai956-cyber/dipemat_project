using Dipemat.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dipemat.Tests.Fixtures;

public sealed class ApiFactory(
    string environment = "Production",
    string connectionString = PostgresFixture.Unreachable,
    Action<IServiceCollection>? configureServices = null) : WebApplicationFactory<Program>
{
    public CapturingLoggerProvider Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);

        // Wins over user secrets, so tests never touch the developer's database.
        builder.UseSetting(DatabaseOptions.ConnectionStringKey, connectionString);

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILoggerProvider>(Logs);
            services.AddSingleton<ProbeCounter>();
            services.AddScoped<IValidator<ProbeCommand>, ProbeValidator>();
            services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, ProbeEndpoints>();
            configureServices?.Invoke(services);
        });
    }
}
