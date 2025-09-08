using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common;

namespace Studio.Api.Extentions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult(this Result result)
    {
        return result.Success
            ? new OkResult()
            : new BadRequestObjectResult(result.Message);
    }
}