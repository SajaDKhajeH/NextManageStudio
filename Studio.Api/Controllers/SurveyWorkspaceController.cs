using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Surveys.Runtime;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class SurveyWorkspaceController : BaseController
{
    /// <summary>Everything a survey admin page renders. <c>page</c> = dashboard | responses | reports.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<SurveyWorkspaceDto>>> Get([FromQuery] string page, CancellationToken ct)
        => await Mediator.Send(new GetSurveyWorkspaceQuery(page), ct);
}
