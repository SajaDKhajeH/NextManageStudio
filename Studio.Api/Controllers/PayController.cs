using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.Cheques;
using Studio.Application.Features.Cheques.Commands.ChangeChequeStatus;
using Studio.Application.Features.Cheques.Commands.CreateChequeBatch;
using Studio.Application.Features.Cheques.Commands.DeleteCheque;
using Studio.Application.Features.Cheques.Commands.UpdateCheque;
using Studio.Application.Features.Cheques.Queries.GetChequeHistory;
using Studio.Application.Features.Cheques.Queries.GetCheques;
using Studio.Application.Features.Finance.Commands;
using Studio.Application.Features.Transactions.Commands.CreatePayment;
using Studio.Application.Features.Transactions.Commands.DeletePayment;
using Studio.Application.Features.Transactions.Queries.GetPaymentBreakdown;
using Studio.Application.Features.Transactions.Queries.GetPayments;
using Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;
using Studio.Shared.Dtos;

namespace Studio.Api.Controllers;

[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class PayController : BaseController
{
    [HttpPost]
    public async Task<ActionResult<Result<long>>> Create([FromBody] CreatePaymentCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpDelete]
    public async Task<ActionResult<Result>> Delete([FromQuery] DeletePaymentCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    /// <summary>Finance V3: void instead of delete (Admin only, reason required). The row stays; a counter-entry cancels it.</summary>
    [HttpPost]
    public async Task<ActionResult<Result>> Void([FromBody] VoidPaymentCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
    [HttpGet]
    public async Task<ActionResult<PaginatedResultDto<PayDto>>> GetPayments([FromQuery] GetPaymentsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
    /// <summary>The invoices (and refunds) one payment was spent on, plus the unallocated remainder.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<PaymentBreakdownDto>>> GetPaymentBreakdown([FromQuery] long paymentId, CancellationToken ct)
        => await Mediator.Send(new GetPaymentBreakdownQuery(paymentId), ct);
    [HttpGet]
    public async Task<ActionResult<List<PaymentsOfProjectDto>>> PaymentsOfProject([FromQuery] GetAllPaymentsOfProjectQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    // ── Cheques (FE-HIGH-06): payment-modal cheque panel + ManageCheque.aspx. Pending cheques are not payments. ──

    /// <summary>Registers the cheques of one payment-modal submit as Pending (idempotent per key).</summary>
    [HttpPost]
    public async Task<ActionResult<Result<ChequeBatchDto>>> CreateChequeBatch([FromBody] CreateChequeBatchCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<PaginatedResultDto<ChequeDto>>>> GetCheques([FromQuery] GetChequesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> UpdateCheque([FromBody] UpdateChequeCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Clearing records the customer payment; Cleared and Returned are final.</summary>
    [HttpPost]
    public async Task<ActionResult<Result>> ChangeChequeStatus([FromBody] ChangeChequeStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> DeleteCheque([FromBody] DeleteChequeCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<Result<ChequeHistoryDto>>> GetChequeHistory([FromQuery] GetChequeHistoryQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);
}
