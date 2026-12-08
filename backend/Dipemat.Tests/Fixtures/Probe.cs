using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Dipemat.Tests.Fixtures;

// Test-only message, validator and endpoints. None of this ships in the application.

public sealed record ProbeAddress(string? ZipCode);

public sealed record ProbeCommand(string? FirstName, int Age, ProbeAddress? Address = null) : IRequest<string>;

public sealed class ProbeValidator : AbstractValidator<ProbeCommand>
{
    public ProbeValidator()
    {
        RuleFor(command => command.FirstName).NotEmpty();
        RuleFor(command => command.Age).GreaterThan(0);
        RuleFor(command => command.Address!.ZipCode).NotEmpty().When(command => command.Address is not null);
    }
}

public sealed class ProbeCounter
{
    private int _handled;

    public int Handled => _handled;

    public void Increment() => Interlocked.Increment(ref _handled);
}

public static class ProbePipeline
{
    /// <summary>
    /// Runs the message through the pipeline behaviors the application registered, as Mediator does.
    /// Mediator cannot dispatch it itself: its handlers are generated when the application is built.
    /// </summary>
    public static ValueTask<string> SendAsync(
        IServiceProvider scope, ProbeCommand command, CancellationToken cancellationToken)
    {
        MessageHandlerDelegate<ProbeCommand, string> next = (_, _) =>
        {
            scope.GetRequiredService<ProbeCounter>().Increment();
            return ValueTask.FromResult("handled");
        };

        foreach (var behavior in scope.GetServices<IPipelineBehavior<ProbeCommand, string>>().Reverse())
        {
            var inner = next;
            next = (message, token) => behavior.Handle(message, inner, token);
        }

        return next(command, cancellationToken);
    }
}

public sealed class ProbeEndpoints : Microsoft.AspNetCore.Hosting.IStartupFilter
{
    public const string ExceptionMarker = "exception-marker-7f3a";

    // Appended after the application pipeline, so its correlation and error handling wrap these.
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        next(app);
        app.UseRouting();
        app.UseEndpoints(Map);
    };

    private static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/__probe/validate", async (ProbeCommand command, HttpContext context) =>
            Results.Text(await ProbePipeline.SendAsync(context.RequestServices, command, context.RequestAborted)));

        endpoints.MapGet("/__probe/throw", IResult () =>
            throw new InvalidOperationException(ExceptionMarker));

        endpoints.MapPost("/__probe/echo", (ProbeCommand command) => Results.NoContent());
    }
}
