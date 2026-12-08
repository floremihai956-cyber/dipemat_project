using Dipemat.Core.Behaviors;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Dipemat.Core;

public static class DependencyInjection
{
    /// <summary>
    /// Registers validators and pipeline behaviors. Each host also calls AddMediator itself,
    /// because the source generator writes that method into the referencing project.
    /// </summary>
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        return services;
    }
}
