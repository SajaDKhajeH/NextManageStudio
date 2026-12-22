using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Contracts;

namespace Studio.Api.Controllers;

/// <summary>چاپ قرارداد پروژه از روی قالب فعال. مدیر و منشی.</summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class ContractController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<ContractAvailabilityDto>>> Availability(CancellationToken ct)
        => await Mediator.Send(new GetContractAvailabilityQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<ContractTemplateChoiceDto>>>> TemplatesForProject([FromQuery] long projectId, CancellationToken ct)
        => await Mediator.Send(new GetContractTemplatesForProjectQuery(projectId), ct);

    [HttpGet]
    public async Task<ActionResult<Result<ContractManualFieldsDto>>> ManualFields([FromQuery] long projectId, [FromQuery] long templateId, CancellationToken ct)
        => await Mediator.Send(new GetContractManualFieldsQuery(projectId, templateId), ct);

    [HttpPost]
    public async Task<ActionResult<Result<ContractRenderedDto>>> Render(RenderContractCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<IActionResult> File([FromQuery] long printId, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetContractFileQuery(printId), ct);
        return result.Success
            ? base.File(result.Data.Content, result.Data.ContentType, result.Data.FileName)
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }
}
