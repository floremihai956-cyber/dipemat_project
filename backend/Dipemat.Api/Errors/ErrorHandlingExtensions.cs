namespace Dipemat.Api.Errors;

public static class ErrorHandlingExtensions
{
    public static IServiceCollection AddApiErrors(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                ApiProblem.Enrich(context.ProblemDetails, context.HttpContext));
        services.AddExceptionHandler<ApiExceptionHandler>();

        // The default throws only in Development: a bad body must behave the same everywhere.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    public static IApplicationBuilder UseApiErrors(this IApplicationBuilder app)
    {
        // Registered in every environment, so the developer exception page never shapes a response.
        app.UseExceptionHandler();

        // Fills error responses that have no body, such as 404 and 405 from routing.
        app.UseStatusCodePages(context =>
            ApiProblem.WriteAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
        return app;
    }
}
