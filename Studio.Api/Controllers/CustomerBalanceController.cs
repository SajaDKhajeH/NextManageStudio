using Microsoft.AspNetCore.Mvc;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Features.CustomerBalances;

namespace Studio.Api.Controllers;

/// <summary>
/// Customer debtors and creditors page (<c>CustomerBalances.aspx</c>). Admin, and a Secretary granted the page (checked by
/// every handler, <see cref="CustomerBalanceAccess"/>; anyone who may open the page can also refund a customer's free credit, per product decision). Debt collection uses the existing <c>/Pay/Create</c>.
/// </summary>
[Authorize(Roles = AuthRolesConstants.CoreStaffs)]
public class CustomerBalanceController : BaseController
{
    /// <summary>One page of debtors/creditors with the totals of every filtered row.</summary>
    [HttpPost]
    public async Task<ActionResult<Result<CustomerBalanceListDto>>> Search([FromBody] SearchCustomerBalancesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Customers for the exact-customer filter (max 20).</summary>
    [HttpGet]
    public async Task<ActionResult<Result<BalanceCustomerLookupResultDto>>> Customers([FromQuery] SearchBalanceCustomersQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>The fresh row of one customer, before a collection or refund.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<CustomerBalanceDetailDto>>> Get([FromQuery] GetCustomerBalanceQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Every family id of the filter (rejected above 500).</summary>
    [HttpPost]
    public async Task<ActionResult<Result<CustomerBalanceSelectionDto>>> Select([FromBody] SelectCustomerBalancesQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    /// <summary>Idempotent refund of a creditor's free credit.</summary>
    [HttpPost]
    public async Task<ActionResult<Result<CustomerBalanceRefundResultDto>>> Refund([FromBody] RefundCustomerBalanceCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Renders the debt SMS for the selection; sends nothing.</summary>
    [HttpPost]
    public async Task<ActionResult<Result<DebtSmsPreviewDto>>> PreviewDebtSms([FromBody] PreviewDebtSmsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Sends the previewed messages (once per token).</summary>
    [HttpPost]
    public async Task<ActionResult<Result<DebtSmsSendResultDto>>> SendDebtSms([FromBody] SendDebtSmsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
