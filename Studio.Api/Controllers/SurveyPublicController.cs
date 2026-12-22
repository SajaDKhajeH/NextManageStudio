using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Application.Features.Surveys.Runtime;

namespace Studio.Api.Controllers;

/// <summary>
/// Anonymous customer survey form. No login or JWT: the token alone authorizes, and it only ever reveals its own invitation.
/// Failures use real HTTP statuses (404 invalid, 410 expired/cancelled, 409 already answered) with a machine <c>code</c>.
/// </summary>
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.SurveyPublic)]
public class SurveyPublicController : BaseController
{
    public class TokenBody
    {
        public string Token { get; set; }
    }

    public class SubmitBody
    {
        public string Token { get; set; }
        public Dictionary<string, JsonElement> Responses { get; set; }
    }

    [HttpPost]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Get([FromBody] TokenBody body, CancellationToken ct)
        => ToResponse(await Mediator.Send(new GetSurveyPublicQuery(body?.Token), ct));

    [HttpPost]
    [RequestSizeLimit(65536)]
    public async Task<IActionResult> Submit([FromBody] SubmitBody body, CancellationToken ct)
        => ToResponse(await Mediator.Send(new SubmitSurveyAnswerCommand { Token = body?.Token, Responses = body?.Responses }, ct));

    private IActionResult ToResponse<T>(SurveyPublicResult<T> r)
    {
        Response.Headers.CacheControl = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return StatusCode(r.HttpStatus, new { success = r.Success, data = r.Data, code = r.Code, message = r.Message });
    }
}
