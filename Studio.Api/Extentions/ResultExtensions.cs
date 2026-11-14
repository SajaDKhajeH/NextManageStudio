using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;

namespace Studio.Api.Extentions;

/// <summary>Single source of truth for mapping Application <see cref="Result"/> failures to HTTP.</summary>
public static class ResultExtensions
{
    public static int ToStatusCode(this ErrorType errorType) => errorType switch
    {
        ErrorType.None => StatusCodes.Status200OK,
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status400BadRequest
    };

    /// <summary>Returns the result envelope with the HTTP status mapped from its <see cref="ErrorType"/>.</summary>
    public static IActionResult ToActionResult(this Result result)
        => new ObjectResult(result) { StatusCode = result.ErrorType.ToStatusCode() };
}
