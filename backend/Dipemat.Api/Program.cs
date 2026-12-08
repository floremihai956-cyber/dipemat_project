using Dipemat.Api.Cli;
using Dipemat.Api.Correlation;
using Dipemat.Api.Errors;
using Dipemat.Api.Health;
using Dipemat.Core;
using Dipemat.Infrastructure;

if (DatabaseCommands.IsCommand(args))
{
    return await DatabaseCommands.RunAsync(args);
}

var builder = WebApplication.CreateBuilder(args);

// In every environment: the default only checks in Development.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);

// Also in code, so a missing appsettings.json cannot bring back the hosting log that prints query strings.
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(Dipemat.Core.DependencyInjection)];
});
builder.Services.AddCore();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiErrors();
builder.Services.AddOpenApi("v1", options =>
    options.ShouldInclude = description =>
        description.RelativePath?.StartsWith("api/v1/", StringComparison.Ordinal) == true);

var app = builder.Build();

app.UseMiddleware<CorrelationMiddleware>();
app.UseApiErrors();

app.MapHealthEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();

return 0;
