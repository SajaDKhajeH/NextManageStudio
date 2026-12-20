using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Site;
using Studio.Application.Features.Site.BankAccounts;
using Studio.Shared.Constants;

namespace Studio.Api.Controllers;

/// <summary>
/// Settings of the booking website that only the studio's administrator may change (bank accounts, payment method).
/// Not the public site API: that is <c>api/site/*</c>. Available once the platform has given the studio the website.
/// </summary>
[Authorize(Policy = StudioPolicies.Admin)]
[RequireTenantFeature(TenantFeatureKeys.BookingWebsite)]
public class SiteAdminController : BaseController
{
    /// <summary>Every fund/bank item with its masked numbers.</summary>
    [HttpGet]
    public async Task<ActionResult<List<BankAccountListItemDto>>> BankAccounts(CancellationToken ct)
        => await Mediator.Send(new GetBankAccountsQuery(), ct);

    /// <summary>One account with its full numbers, for the edit form.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<BankAccountDto>>> BankAccount([FromQuery] long itemId, CancellationToken ct)
        => await Mediator.Send(new GetBankAccountQuery(itemId), ct);

    [HttpGet]
    public async Task<ActionResult<Result<List<BankAccountChangeDto>>>> BankAccountChanges([FromQuery] long itemId, CancellationToken ct)
        => await Mediator.Send(new GetBankAccountChangesQuery(itemId), ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SaveBankAccount(SaveBankAccountCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet]
    public async Task<ActionResult<SitePaymentSettingsDto>> PaymentSettings(CancellationToken ct)
        => await Mediator.Send(new GetSitePaymentSettingsQuery(), ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SavePaymentMode(SavePaymentModeCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Deposit, hold time, lead time, on/off state and the setup checklist.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<SiteSettingsDto>>> Settings(CancellationToken ct)
        => await Mediator.Send(new GetSiteSettingsQuery(), ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SaveSettings(SaveSiteSettingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    /// <summary>Switch the website on or off; the server refuses «on» while an essential checklist item is missing.</summary>
    [HttpPut]
    public async Task<ActionResult<Result>> SetEnabled(SetSiteEnabledCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
