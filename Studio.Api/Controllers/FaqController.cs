using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Authorization;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Features.Help.Faq;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

/// <summary>
/// The panel's frequently asked questions. Platform-wide like the tutorials: staff read and search, only a platform admin edits.
/// A question without an answer becomes a support conversation (<see cref="SupportTicketController"/> lists and answers it).
/// </summary>
public class FaqController : BaseController
{
    // Nullable on purpose: this project has nullable on, so a plain string field would be required by model binding.
    public sealed record AskBody(Guid ClientRequestId, string? Question, int? FaqItemId, string? PageUrl, string? AppVersion, string? Viewport);

    [HttpGet]
    public async Task<ActionResult<Result<FaqListDto>>> List(CancellationToken ct)
        => await Mediator.Send(new GetFaqListQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<int>>>> Search([FromQuery] string? q, CancellationToken ct)
        => await Mediator.Send(new SearchFaqQuery(q!), ct);

    [HttpPost, EnableRateLimiting(RateLimitPolicies.SupportTicket)]
    public async Task<ActionResult<Result<SupportTicketCreatedDto>>> Ask([FromBody] AskBody body, CancellationToken ct)
        => await Mediator.Send(new CreateSupportTicketCommand(body.ClientRequestId, body.Question!, null!, SupportSeverity.Workaround,
            body.PageUrl!, body.AppVersion!, Request.Headers.UserAgent.ToString(), body.Viewport!, null!, [],
            SupportTicketKind.Question, body.FaqItemId), ct);

    // ---- Platform admin only ----

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<FaqAdminDto>>> Manage(CancellationToken ct)
        => await Mediator.Send(new GetFaqAdminQuery(), ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> SaveItem([FromBody] SaveFaqItemCommand command, CancellationToken ct)
        => await Mediator.Send(command with { SavedBy = PlatformUserName }, ct);

    [HttpDelete, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> DeleteItem([FromQuery] int id, CancellationToken ct)
        => await Mediator.Send(new DeleteFaqItemCommand(id), ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> ReorderItems([FromBody] ReorderFaqItemsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<int>>> SaveCategory([FromBody] SaveFaqCategoryCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> DeleteCategory([FromQuery] int id, CancellationToken ct)
        => await Mediator.Send(new DeleteFaqCategoryCommand(id), ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> ReorderCategories([FromBody] ReorderFaqCategoriesCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    // Who is saving comes from the token, never from the body.
    private string? PlatformUserName
        => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(JwtRegisteredClaimNames.NameId)?.Value;
}
