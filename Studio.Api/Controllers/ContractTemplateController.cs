using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Application.Common;
using Studio.Application.Features.Contracts;

namespace Studio.Api.Controllers;

/// <summary>قالب‌های قرارداد مشتری (فایل Word استودیو). مدیریت قالب فقط برای مدیر است.</summary>
[Authorize(Policy = StudioPolicies.Admin)]
public class ContractTemplateController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<List<ContractFieldDto>>>> Fields(CancellationToken ct)
        => await Mediator.Send(new GetContractFieldsQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<ContractTemplateListItemDto>>>> List(CancellationToken ct)
        => await Mediator.Send(new ListContractTemplatesQuery(), ct);

    [HttpGet]
    public async Task<ActionResult<Result<ContractTemplateDetailDto>>> Get([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetContractTemplateQuery(id), ct);

    /// <summary>حداکثر ۵ مگابایت docx (base64)؛ بدنه تا حدود ۷ مگابایت.</summary>
    [HttpPost, RequestSizeLimit(8 * 1024 * 1024)]
    public async Task<ActionResult<Result<ContractAnalyzeDto>>> Analyze(AnalyzeContractCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost, RequestSizeLimit(1024 * 1024)]
    public async Task<ActionResult<Result<ContractSavedDto>>> Save(SaveContractTemplateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> SetActive(SetContractTemplateActiveCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<IActionResult> Download([FromQuery] long id, [FromQuery] string kind, CancellationToken ct)
    {
        var result = await Mediator.Send(new DownloadContractTemplateQuery(id, kind), ct);
        return result.Success
            ? File(result.Data.Content, result.Data.ContentType, result.Data.FileName)
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }
}
