using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Contracts;
using Studio.Application.Features.Invoices.Templates;

namespace Studio.Api.Controllers;

/// <summary>قالب تصویری فاکتور (یکی برای هر آتلیه). چاپ مثل فاکتور برای پرسنل اصلی؛ ویرایش قالب فقط مدیر.</summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class InvoiceTemplateController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<InvoiceTemplateStateDto>>> Get(CancellationToken ct)
        => await Mediator.Send(new GetInvoiceTemplateQuery(), ct);

    [HttpGet]
    public async Task<IActionResult> Image(CancellationToken ct)
    {
        var result = await Mediator.Send(new GetInvoiceTemplateImageQuery(), ct);
        return result.Success
            ? File(result.Data.Content, result.Data.ContentType)
            : Ok(new Result(false, result.Message) { ErrorType = result.ErrorType });
    }

    [HttpGet]
    public async Task<ActionResult<Result<InvoicePrintDataDto>>> PrintData([FromQuery] long invoiceId, CancellationToken ct)
        => await Mediator.Send(new GetInvoiceTemplatePrintDataQuery(invoiceId), ct);

    [HttpGet]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<List<ContractFieldDto>>>> Fields(CancellationToken ct)
        => await Mediator.Send(new GetInvoiceTemplateFieldsQuery(), ct);

    /// <summary>تصویر حداکثر ۸ مگابایت (base64)؛ بدنه تا حدود ۱۱ مگابایت.</summary>
    [HttpPost, RequestSizeLimit(12 * 1024 * 1024)]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result>> Save(SaveInvoiceTemplateCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpDelete]
    [Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result>> Delete(CancellationToken ct)
        => await Mediator.Send(new DeleteInvoiceTemplateCommand(), ct);
}
