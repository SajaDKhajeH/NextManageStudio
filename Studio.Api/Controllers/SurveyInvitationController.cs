using Studio.Api.Filter;
using Studio.Shared.Constants;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Surveys.Runtime;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
[RequireTenantFeature(TenantFeatureKeys.Survey)]
public class SurveyInvitationController : BaseController
{
    public class ApproveBody
    {
        public string? Recipient { get; set; }
    }

    [HttpPost]
    public async Task<ActionResult<Result>> Approve([FromQuery] long id, [FromBody] ApproveBody body, CancellationToken ct)
        => await Mediator.Send(new ApproveSurveyInvitationCommand { Id = id, Recipient = body?.Recipient }, ct);

    [HttpGet]
    public async Task<ActionResult<Result<SurveyLinkDto>>> GetLink([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetSurveyInvitationLinkQuery(id), ct);
}
