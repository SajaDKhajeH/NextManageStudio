using Studio.Api.Filter;
using Studio.Shared.Constants;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Surveys.Settings;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
[RequireTenantFeature(TenantFeatureKeys.Survey)]
public class SurveySettingController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<SurveySettingsDto>> Get(CancellationToken ct)
        => await Mediator.Send(new GetSurveySettingsQuery(), ct);

    [HttpPut]
    [Authorize(Roles = AuthRolesConstants.Admin)]
    public async Task<ActionResult<Result>> Save(SaveSurveySettingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
