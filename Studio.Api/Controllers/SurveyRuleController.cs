using Studio.Api.Filter;
using Studio.Shared.Constants;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Surveys.Rules;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
[RequireTenantFeature(TenantFeatureKeys.Survey)]
public class SurveyRuleController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<SurveyRuleDto>>> GetAll(CancellationToken ct)
        => await Mediator.Send(new GetSurveyRulesQuery(), ct);

    [HttpPost]
    public async Task<ActionResult<Result<long>>> Save(SaveSurveyRuleCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
