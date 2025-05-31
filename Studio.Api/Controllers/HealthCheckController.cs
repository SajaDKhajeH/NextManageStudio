using Microsoft.AspNetCore.Mvc;

namespace Studio.Api.Controllers;

public class HealthCheckController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<string>> Check()
    {
        return await Task.FromResult("OK");
    }
}
