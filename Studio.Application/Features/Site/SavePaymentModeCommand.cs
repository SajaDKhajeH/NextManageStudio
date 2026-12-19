using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Site;

public class SitePaymentSettingsDto
{
    public SitePaymentMode PaymentMode { get; set; }
    public bool GatewayReady { get; set; }
    /// <summary>Why the gateway option is unavailable, for the panel to show next to it.</summary>
    public string GatewayUnavailableReason { get; set; }
    public int UsableBankAccounts { get; set; }
    public string ReceiptUnavailableReason { get; set; }
}

public record GetSitePaymentSettingsQuery : IRequest<SitePaymentSettingsDto>;

public record SavePaymentModeCommand(SitePaymentMode PaymentMode) : IRequest<Result>;

internal static class SitePaymentSetup
{
    public static async Task<(bool GatewayReady, int UsableAccounts)> ReadAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        var keys = new[] { SettingKeys.PaymentGatewayName, SettingKeys.MerchentCode, SettingKeys.Novin_CorporationPin };
        var settings = await uow.Settings.AsNoTracking().Where(x => keys.Contains(x.Key)).Select(x => new { x.Key, x.Value }).ToListAsync(ct);
        var ready = SitePaymentRules.IsGatewayReady(key => settings.FirstOrDefault(s => s.Key == key)?.Value);
        var accounts = await uow.BankAccountProfiles.AsNoTracking()
            .CountAsync(x => x.ShownOnSite && (x.CardNumber != null || x.Sheba != null), ct);
        return (ready, accounts);
    }
}

public class GetSitePaymentSettingsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSitePaymentSettingsQuery, SitePaymentSettingsDto>
{
    public async Task<SitePaymentSettingsDto> Handle(GetSitePaymentSettingsQuery request, CancellationToken ct)
    {
        var mode = await uow.SiteProfiles.AsNoTracking().Select(x => (SitePaymentMode?)x.PaymentMode).FirstOrDefaultAsync(ct) ?? SitePaymentMode.NoPayment;
        var (gatewayReady, accounts) = await SitePaymentSetup.ReadAsync(uow, ct);
        return new SitePaymentSettingsDto
        {
            PaymentMode = mode,
            GatewayReady = gatewayReady,
            GatewayUnavailableReason = gatewayReady ? null : SitePaymentRules.GatewayNotReady,
            UsableBankAccounts = accounts,
            ReceiptUnavailableReason = accounts > 0 ? null : SitePaymentRules.NoBankAccount
        };
    }
}

public class SavePaymentModeCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SavePaymentModeCommand, Result>
{
    public async Task<Result> Handle(SavePaymentModeCommand request, CancellationToken cancellationToken)
        => await uow.ExecuteInTransactionAsync(async ct =>
        {
            // The same lock the bank-account save takes per account would not cover "last account hidden"; one per studio does.
            await uow.AcquireExclusiveLockAsync("site-payment", ct);

            var (gatewayReady, accounts) = await SitePaymentSetup.ReadAsync(uow, ct);
            var check = SitePaymentRules.Check(request.PaymentMode, gatewayReady, accounts);
            if (!check.Success)
                return check;

            var profile = await uow.SiteProfiles.FirstOrDefaultAsync(ct);
            if (profile is null)
            {
                profile = new SiteProfile { CreatedAtUtc = DateTime.UtcNow };
                uow.SiteProfiles.Add(profile);
            }
            profile.PaymentMode = request.PaymentMode;
            profile.UpdatedAtUtc = DateTime.UtcNow;

            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? Result.Ok() : saved;
        }, cancellationToken);
}
