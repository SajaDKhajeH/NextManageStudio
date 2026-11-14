using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ValidationException = Studio.Application.Common.Exceptions.ValidationException;

namespace Studio.Api.ExceptionHandling;

/// <summary>
/// Converts <see cref="ValidationException"/> raised by the MediatR validation pipeline
/// into an RFC 7807 <see cref="ValidationProblemDetails"/> (HTTP 400).
/// </summary>
internal sealed class ValidationExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ValidationExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validationException)
            return false;

        logger.LogInformation("Request validation failed for {Path}: {@Errors}",
            httpContext.Request.Path, validationException.Errors);

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ValidationProblemDetails(validationException.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred."
            }
        });
    }
}
