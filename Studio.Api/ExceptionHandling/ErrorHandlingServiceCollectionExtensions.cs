namespace Studio.Api.ExceptionHandling;

internal static class ErrorHandlingServiceCollectionExtensions
{
    /// <summary>
    /// Registers RFC 7807 ProblemDetails and the ordered exception-handler chain
    /// (specific handlers first, <see cref="GlobalExceptionHandler"/> last).
    /// </summary>
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions.TryAdd("traceId", context.HttpContext.TraceIdentifier));

        services.AddExceptionHandler<ValidationExceptionHandler>();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
