using Studio.Api.Filter;
using Studio.Shared.Constants;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Surveys.Templates;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
[RequireTenantFeature(TenantFeatureKeys.Survey)]
public class SurveyTemplateController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<List<SurveyTemplateDto>>> GetAll(CancellationToken ct)
        => await Mediator.Send(new GetSurveyTemplatesQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<SurveyVersionDto>>>> GetVersions([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetSurveyTemplateVersionsQuery(id), ct);

    /// <summary>Creates (Id empty) or updates the draft of a questionnaire. Published versions are never touched.</summary>
    [HttpPost]
    public async Task<ActionResult<Result<long>>> SaveDraft(SaveSurveyTemplateDraftCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result<int>>> Publish([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new PublishSurveyTemplateCommand(id), ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SetActive([FromQuery] long id, [FromQuery] bool isActive, CancellationToken ct)
        => await Mediator.Send(new SetSurveyTemplateActiveCommand(id, isActive), ct);
}
