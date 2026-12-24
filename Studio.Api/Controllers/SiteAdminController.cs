using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Site;
using Studio.Application.Features.Site.BankAccounts;
using Studio.Domain.Entities;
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

    /// <summary>Patterns, project types, branches, halls and sample pictures, for the settings page.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<SiteCatalogAdminDto>>> Catalog(CancellationToken ct)
        => await Mediator.Send(new GetSiteCatalogAdminQuery(), ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SavePattern(SaveSitePatternCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SaveTopic(SaveSiteTopicCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SaveLocation(SaveSiteLocationCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SaveHallTopic(SaveSiteHallTopicCommand command, CancellationToken ct) => await Mediator.Send(command, ct);

    public class MediaForm
    {
        public int Purpose { get; set; }
        public long? TopicItemId { get; set; }
        public IFormFile File { get; set; }
    }

    /// <summary>A logo (replaces the old one) or a sample picture. The image type comes from the file's content.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 3 * 1024 * 1024)]
    public async Task<ActionResult<Result<Guid>>> UploadMedia([FromForm] MediaForm form, CancellationToken ct)
    {
        if (form.File is null || form.File.Length == 0 || form.File.Length > SiteMedia.MaxBytes)
            return Result<Guid>.Invalid(form.File is { Length: > 0 } ? SiteMediaRules.TooLarge : SiteMediaRules.Empty);
        using var buffer = new MemoryStream();
        await form.File.CopyToAsync(buffer, ct);
        return await Mediator.Send(new UploadSiteMediaCommand((SiteMediaPurpose)form.Purpose, form.TopicItemId, buffer.ToArray()), ct);
    }

    [HttpDelete]
    public async Task<ActionResult<Result>> DeleteMedia([FromQuery] Guid publicId, CancellationToken ct)
        => await Mediator.Send(new DeleteSiteMediaCommand(publicId), ct);

    /// <summary>A site picture for the settings page (the public one answers only while the site is on).</summary>
    [HttpGet]
    public async Task<IActionResult> Media([FromQuery] Guid publicId, CancellationToken ct)
    {
        var result = await Mediator.Send(new GetSiteMediaAdminQuery(publicId), ct);
        if (!result.Success)
            return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(result.Data.Content, result.Data.ContentType);
    }

    /// <summary>Texts of the website's own SMS and the numbers that hear about new requests.</summary>
    [HttpGet]
    public async Task<ActionResult<Result<SiteSmsSettingsDto>>> SmsSettings(CancellationToken ct)
        => await Mediator.Send(new GetSiteSmsSettingsQuery(), ct);

    [HttpPut]
    public async Task<ActionResult<Result>> SaveSmsSettings(SaveSiteSmsSettingsCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);
}
