using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Finance.Commands;
using Studio.Application.Features.Finance.Queries;

namespace Studio.Api.Controllers;

/// <summary>
/// Finance V3: per-entity financial status (customer / project / invoice) for the payment and invoice modals, the project
/// «مالی» stage and the customer finance modal (<c>assets/js/studio-v3/studio-finance-v3.js</c>). Refund is Admin-only
/// and enforced in its handler (Forbidden envelope, as Pay/Delete does).
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class FinanceController : BaseController
{
    [HttpGet]
    public async Task<ActionResult<Result<PaymentContextDto>>> PaymentContext([FromQuery] GetPaymentContextQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<InvoiceStatusDto>>> InvoiceStatus([FromQuery] GetInvoiceStatusQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<AvailableCreditDto>>>> AvailableCredit([FromQuery] GetAvailableCreditQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ProjectSummaryDto>>> ProjectSummary([FromQuery] GetProjectSummaryQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet]
    public async Task<ActionResult<Result<CustomerStatementDto>>> CustomerStatement([FromQuery] GetCustomerStatementQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> ApplyCredit([FromBody] ApplyCreditCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result<long>>> RefundCredit([FromBody] RefundCreditCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
