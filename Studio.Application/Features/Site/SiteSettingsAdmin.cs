using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Site;

/// <summary>One line of the setup checklist: what is missing, whether it blocks switching the site on, and where to fix it in the panel.</summary>
public sealed record SiteChecklistItem(string Key, string Title, bool Done, bool Essential, string Hint, string Link);

/// <summary>
/// What must be true before the website goes live, and what only deserves a warning. Pure: the handler gathers the facts,
/// the server refuses activation from the same list the panel shows.
/// </summary>
public static class SiteReadiness
{
    public const int MinHold = 5, MaxHold = 120, MaxLead = 7 * 24 * 60;

    public sealed record Facts(
        bool HasBookingUrl, int OfferedTopics, SitePaymentMode Mode, decimal Deposit, bool GatewayReady, int UsableAccounts,
        int OfferedHalls, IReadOnlyList<string> HallsWithoutShifts, bool HasContact, IReadOnlyList<string> TopicsWithoutFinalizedSms = null);

    public static List<SiteChecklistItem> Build(Facts f)
    {
        var payNeedsSetup = f.Mode != SitePaymentMode.NoPayment;
        var paySetup = SitePaymentRules.Check(f.Mode, f.GatewayReady, f.UsableAccounts).Success;
        var list = new List<SiteChecklistItem>
        {
            new("address", "نشانی سایت نوبت‌دهی آتلیه", f.HasBookingUrl, true,
                "نشانی سایت را مدیر پلتفرم در «مدیریت آتلیه‌ها»، خانه «آدرس سایت نوبت‌دهی» ثبت می‌کند؛ بدون آن سایت آتلیه را نمی‌شناسد.", "support"),
            new("topics", "حداقل یک نوع عکاسی قابل رزرو", f.OfferedTopics > 0, true,
                "یک نوع عکاسی را نمایش بدهید، الگوی فرم آن را انتخاب کنید و یک سالن فعال زیر شعبه‌ای با شهر و آدرس برایش بگذارید.", "services"),
            new("payment", "روش پرداخت کامل است", paySetup, true,
                payNeedsSetup ? "برای روش انتخاب‌شده حساب بانکی نمایش‌داده‌شده یا تنظیمات درگاه لازم است." : "", "payment"),
            new("deposit", "مبلغ بیعانه", !payNeedsSetup || f.Deposit > 0, true,
                "با روش پرداخت فعال، مبلغ بیعانه باید بیشتر از صفر باشد.", "payment"),
            new("shifts", "شیفت سالن‌ها برای دو ماه پیش رو", f.OfferedHalls > 0 && f.HallsWithoutShifts.Count == 0, false,
                f.HallsWithoutShifts.Count == 0 ? "برای سالن‌های قابل رزرو شیفت ثبت شده است."
                    : "این سالن‌ها شیفت ثبت‌شده ندارند و مشتری برایشان نوبتی نمی‌بیند: " + string.Join("، ", f.HallsWithoutShifts), "shifts"),
            // «قطعی شدن نوبت» is the customer's only word after a receipt is approved or a gateway payment lands; it is off until a topic turns it on.
            new("finalized-sms", "پیامک «قطعی شدن نوبت» برای نوع‌های عکاسی", !payNeedsSetup || (f.TopicsWithoutFinalizedSms?.Count ?? 0) == 0, false,
                "برای این نوع‌ها پیامک «قطعی شدن نوبت» خاموش است و مشتری بعد از تأیید پرداخت پیامی نمی‌گیرد: "
                + string.Join("، ", f.TopicsWithoutFinalizedSms ?? []) + ". در «اطلاعات پایه» روشنش کنید.", "basicdata"),
            new("contact", "تلفن تماس آتلیه", f.HasContact, false, "تلفن یا موبایل آتلیه را در تنظیمات آتلیه وارد کنید تا مشتری بتواند تماس بگیرد.", "tenant"),
        };
        return list;
    }

    public static bool CanActivate(IEnumerable<SiteChecklistItem> list) => list.All(x => !x.Essential || x.Done);

    public static Result CheckSettings(decimal deposit, int holdMinutes, int minLeadMinutes, SitePaymentMode mode)
    {
        if (deposit < 0 || deposit > 100_000_000_000m)
            return Result.Invalid("مبلغ بیعانه معتبر نیست");
        if (mode != SitePaymentMode.NoPayment && deposit <= 0)
            return Result.Invalid("با روش پرداخت فعال، مبلغ بیعانه باید بیشتر از صفر باشد");
        if (holdMinutes < MinHold || holdMinutes > MaxHold)
            return Result.Invalid($"مهلت نگه‌داشتن نوبت باید بین {MinHold} و {MaxHold} دقیقه باشد");
        if (minLeadMinutes < 0 || minLeadMinutes > MaxLead)
            return Result.Invalid("حداقل فاصله تا نوبت معتبر نیست");
        return Result.Ok();
    }
}

public sealed record SiteSettingsDto(
    bool Enabled, decimal DepositAmount, int HoldMinutes, int MinLeadMinutes, string PaymentMode, bool IsToman, bool CanActivate, List<SiteChecklistItem> Checklist);

public record GetSiteSettingsQuery : IRequest<Result<SiteSettingsDto>>;
public record SaveSiteSettingsCommand(decimal DepositAmount, int HoldMinutes, int MinLeadMinutes) : IRequest<Result>;
public record SetSiteEnabledCommand(bool Enabled) : IRequest<Result>;

internal static class SiteSettingsLoader
{
    public static async Task<(SiteProfile Profile, List<SiteChecklistItem> Checklist)> LoadAsync(IStudioUnitOfWork uow, ICurrentTenantService tenant, CancellationToken ct, bool track = false)
    {
        var profile = track ? await uow.SiteProfiles.FirstOrDefaultAsync(ct) : await uow.SiteProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        var mode = profile?.PaymentMode ?? SitePaymentMode.NoPayment;
        var (gatewayReady, accounts) = await SitePaymentSetup.ReadAsync(uow, ct);

        var patterns = await SiteCatalogLoader.PatternsAsync(uow, ct);
        var topics = await uow.SiteTopics.AsNoTracking().Where(x => x.Shown).ToListAsync(ct);
        var topicItems = (await SiteCatalogLoader.ItemsAsync(uow, Categories.ProjectType, ct)).Where(x => x.Active).ToDictionary(x => x.Id);
        var hallTopics = await uow.HallTopics.AsNoTracking().Where(x => x.Active).ToListAsync(ct);
        var halls = await SiteCatalogLoader.ItemsAsync(uow, Categories.Hall, ct);
        var locations = await SiteCatalogLoader.ItemsAsync(uow, Categories.Location, ct);
        var profiles = await uow.LocationProfiles.AsNoTracking().ToDictionaryAsync(x => x.ItemId, ct);

        var offeredTopics = 0;
        var offeredTopicItems = new List<long>();
        var offeredHallIds = new HashSet<long>();
        foreach (var topic in topics)
        {
            if (!topicItems.ContainsKey(topic.ItemId) || !SiteBookingRules.IsTopicOffered(topic, patterns))
                continue;
            var offered = SiteCatalog.OfferedLocations(topic, patterns, hallTopics, halls, locations, profiles);
            if (offered.Count == 0)
                continue;
            offeredTopics++;
            offeredTopicItems.Add(topic.ItemId);
            foreach (var h in offered.SelectMany(l => l.Halls))
                offeredHallIds.Add(h.Id);
        }

        // A hall with no working day carrying a shift in the next 60 days shows the customer an empty calendar.
        var today = DateOnly.FromDateTime(DateTime.Now);
        var to = today.AddDays(60);
        var withShifts = (await uow.StudioWorkDays.AsNoTracking()
            .Where(x => offeredHallIds.Contains(x.HallId) && !x.IsOff && x.MiladiDate >= today && x.MiladiDate <= to && x.Shifts.Any())
            .Select(x => x.HallId).Distinct().ToListAsync(ct)).ToHashSet();
        var without = halls.Where(h => offeredHallIds.Contains(h.Id) && !withShifts.Contains(h.Id)).Select(h => h.Title).ToList();

        var finalizedOn = (await uow.ProjectTypeNotificationTemplates.AsNoTracking()
            .Where(x => x.Key == Domain.NotifyHelper.ScheduleReminder.ScheduleFinalizedKey && x.Active && offeredTopicItems.Contains(x.ProjectTypeId))
            .Select(x => x.ProjectTypeId).ToListAsync(ct)).ToHashSet();
        var withoutFinalized = offeredTopicItems.Where(id => !finalizedOn.Contains(id)).Select(id => topicItems[id].Title).ToList();

        var contact = await uow.Tenants.AsNoTracking().Where(x => x.Id == tenant.CurrentTenant.TenantId)
            .Select(x => new { x.BookingUrl, x.Tel, x.Mobile }).SingleOrDefaultAsync(ct);
        var facts = new SiteReadiness.Facts(WebsiteHost.Normalize(contact?.BookingUrl) is not null, offeredTopics, mode, profile?.DepositAmount ?? 0,
            gatewayReady, accounts, offeredHallIds.Count, without, SiteCatalog.ContactPhone(contact?.Tel, contact?.Mobile) is { Length: > 0 }, withoutFinalized);
        return (profile, SiteReadiness.Build(facts));
    }
}

public class GetSiteSettingsQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenant) : IRequestHandler<GetSiteSettingsQuery, Result<SiteSettingsDto>>
{
    public async Task<Result<SiteSettingsDto>> Handle(GetSiteSettingsQuery request, CancellationToken ct)
    {
        var (profile, list) = await SiteSettingsLoader.LoadAsync(uow, tenant, ct);
        return Result<SiteSettingsDto>.Ok(new SiteSettingsDto(
            profile?.Enabled ?? false, profile?.DepositAmount ?? 0, profile?.HoldMinutes ?? SiteProfile.DefaultHoldMinutes,
            profile?.MinLeadMinutes ?? SiteProfile.DefaultMinLeadMinutes, (profile?.PaymentMode ?? SitePaymentMode.NoPayment).ToString(),
            await Features.CustomerBalances.CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct),
            SiteReadiness.CanActivate(list), list));
    }
}

public class SaveSiteSettingsCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveSiteSettingsCommand, Result>
{
    public async Task<Result> Handle(SaveSiteSettingsCommand c, CancellationToken cancellationToken)
        => await uow.ExecuteInTransactionAsync(async ct =>
        {
            await uow.AcquireExclusiveLockAsync("site-payment", ct);
            var profile = await uow.SiteProfiles.FirstOrDefaultAsync(ct);
            var check = SiteReadiness.CheckSettings(c.DepositAmount, c.HoldMinutes, c.MinLeadMinutes, profile?.PaymentMode ?? SitePaymentMode.NoPayment);
            if (!check.Success)
                return check;
            if (profile is null)
            {
                profile = new SiteProfile { CreatedAtUtc = DateTime.UtcNow };
                uow.SiteProfiles.Add(profile);
            }
            profile.DepositAmount = c.DepositAmount;
            profile.HoldMinutes = c.HoldMinutes;
            profile.MinLeadMinutes = c.MinLeadMinutes;
            profile.UpdatedAtUtc = DateTime.UtcNow;
            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? Result.Ok() : saved;
        }, cancellationToken);
}

/// <summary>Switching the site on is refused while an essential item of the checklist is missing; switching it off is always allowed.</summary>
public class SetSiteEnabledCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenant) : IRequestHandler<SetSiteEnabledCommand, Result>
{
    public async Task<Result> Handle(SetSiteEnabledCommand c, CancellationToken cancellationToken)
        => await uow.ExecuteInTransactionAsync(async ct =>
        {
            await uow.AcquireExclusiveLockAsync("site-payment", ct);
            var (profile, list) = await SiteSettingsLoader.LoadAsync(uow, tenant, ct, track: true);
            if (c.Enabled && !SiteReadiness.CanActivate(list))
                return Result.Invalid("برای فعال‌سازی ابتدا موارد ضروری چک‌لیست را کامل کنید: "
                    + string.Join("، ", list.Where(x => x.Essential && !x.Done).Select(x => x.Title)));
            if (profile is null)
            {
                if (!c.Enabled)
                    return Result.Ok();
                profile = new SiteProfile { CreatedAtUtc = DateTime.UtcNow };
                uow.SiteProfiles.Add(profile);
            }
            profile.Enabled = c.Enabled;
            profile.UpdatedAtUtc = DateTime.UtcNow;
            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? Result.Ok() : saved;
        }, cancellationToken);
}
