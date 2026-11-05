using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Studio.Api.Extentions;
using Studio.Api.Options;
using Studio.Application.Common;

namespace Studio.Api.Filter;

/// <summary>
/// Global MVC result filter: applies the central <see cref="ResultExtensions.ToStatusCode"/> mapping to any
/// failed <see cref="Result"/> returned by an action, so controllers never pick status codes ad hoc.
/// Gated by <see cref="ApiResponseOptions.MapFailuresToHttpStatusCodes"/>.
/// </summary>
internal sealed class ResultHttpStatusFilter(IOptions<ApiResponseOptions> options) : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (!options.Value.MapFailuresToHttpStatusCodes)
            return;

        if (context.Result is ObjectResult { Value: Result { IsFailure: true } result } objectResult
            && objectResult.StatusCode is null or StatusCodes.Status200OK)
        {
            objectResult.StatusCode = result.ErrorType.ToStatusCode();
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
