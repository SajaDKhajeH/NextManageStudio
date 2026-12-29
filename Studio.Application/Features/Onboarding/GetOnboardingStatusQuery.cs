using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Onboarding;

/// <summary>One line of GettingStarted.aspx. The page owns the texts and links; the server only says what the studio's data shows.</summary>
/// <param name="Key">See <see cref="OnboardingSteps"/>; the page matches its text by this key.</param>
/// <param name="Essential">Booking, payment or invoicing does not work without it.</param>
/// <param name="Count">How many usable rows exist, where a number means something to the reader; otherwise <c>null</c>.</param>
public sealed record OnboardingStepDto(string Key, bool Essential, bool Done, int? Count);

/// <param name="Ready">Every essential step is done.</param>
/// <param name="AutoOpen">The administrator is taken to the page after sign-in.</param>
public sealed record OnboardingStatusDto(bool Ready, bool AutoOpen, List<OnboardingStepDto> Steps);

/// <summary>The rules of the getting-started checklist, apart from the queries that collect the facts.</summary>
public static class OnboardingSteps
{
    public const string Location = "location";
    public const string Hall = "hall";
    public const string CashBank = "cash-bank";
    public const string Products = "products";
    public const string Personnel = "personnel";
    public const string Shifts = "shifts";
    public const string ProjectTypes = "project-types";
    public const string Finance = "finance";
    public const string ContractTemplate = "contract-template";
    public const string InvoiceTemplate = "invoice-template";
    public const string Sms = "sms";

    public sealed record Facts(
        int Locations, int Halls, int CashBanks, int PricedProducts, int Colleagues, bool HasUpcomingShift, int ProjectTypes,
        bool SettingsSaved, bool HasContractTemplate, bool HasInvoiceTemplate, string SmsApiKey, string SmsSender, bool AutoOpenStopped);

    public static OnboardingStatusDto Build(Facts f)
    {
        List<OnboardingStepDto> steps =
        [
            new(Location, true, f.Locations > 0, f.Locations),
            new(Hall, true, f.Halls > 0, f.Halls),
            new(CashBank, true, f.CashBanks > 0, f.CashBanks),
            new(Products, true, f.PricedProducts > 0, f.PricedProducts),
            new(Personnel, false, f.Colleagues > 0, f.Colleagues),
            new(Shifts, false, f.HasUpcomingShift, null),
            new(ProjectTypes, false, f.ProjectTypes > 0, f.ProjectTypes),
            new(Finance, false, f.SettingsSaved, null),
            new(ContractTemplate, false, f.HasContractTemplate, null),
            new(InvoiceTemplate, false, f.HasInvoiceTemplate, null),
            new(Sms, false, IsRealSmsAccount(f.SmsApiKey, f.SmsSender), null)
        ];
        var ready = steps.All(x => !x.Essential || x.Done);
        return new OnboardingStatusDto(ready, !ready && !f.AutoOpenStopped, steps);
    }

    /// <summary>A new studio is seeded with the setting's own name as its value; that is not an account.</summary>
    private static bool IsRealSmsAccount(string apiKey, string sender)
        => !string.IsNullOrWhiteSpace(apiKey) && apiKey != SettingKeys.KavenegarApiKey
        && !string.IsNullOrWhiteSpace(sender) && sender != SettingKeys.KavenegarSender;
}

/// <summary>GettingStarted.aspx: what the current studio has already set up, read from its data (nothing is ticked by hand).</summary>
public record GetOnboardingStatusQuery : IRequest<Result<OnboardingStatusDto>>;

public class GetOnboardingStatusQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetOnboardingStatusQuery, Result<OnboardingStatusDto>>
{
    private static readonly short[] CountedCategories =
        [(short)Categories.Location, (short)Categories.FundAndBank, (short)Categories.ProjectType];

    private static readonly string[] SettingNames =
        [SettingKeys.InvoiceTaxEnabled, SettingKeys.KavenegarApiKey, SettingKeys.KavenegarSender, SettingKeys.OnboardingAutoOpenStopped];

    public async Task<Result<OnboardingStatusDto>> Handle(GetOnboardingStatusQuery request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var today = DateOnly.FromDateTime(DateTime.Now); // work days are stored as local dates

        var counts = (await uow.Items.AsNoTracking()
                .Where(x => x.Active && CountedCategories.Contains(x.CategoryId))
                .GroupBy(x => x.CategoryId)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToListAsync(ct))
            .ToDictionary(x => x.CategoryId, x => x.Count);

        // The calendar lists halls under their location, so a hall without an active one cannot be booked.
        var halls = await uow.Items.AsNoTracking()
            .CountAsync(x => x.Active && x.CategoryId == (short)Categories.Hall && x.Parent != null && x.Parent.Active, ct);
        var products = await uow.Products.AsNoTracking().CountAsync(x => x.Active && x.SalePrice > 0, ct);
        var colleagues = await uow.UserRoles.AsNoTracking()
            .Where(x => x.Active && x.User.Active && x.RoleId != (byte)Studio.Domain.Enums.Roles.Admin)
            .Select(x => x.UserId).Distinct().CountAsync(ct);
        var hasShift = await uow.StudioWorkDays.AsNoTracking().AnyAsync(x => x.MiladiDate >= today && x.Shifts.Any(), ct);
        var hasContract = await uow.ContractTemplates.AsNoTracking().AnyAsync(x => x.IsActive, ct);
        var hasInvoice = await uow.InvoiceTemplates.AsNoTracking().AnyAsync(ct);

        // Duplicate keys (no unique index guaranteed): the first row wins, as in StudioSettingsStore.
        var settings = (await uow.Settings.AsNoTracking()
                .Where(x => x.TenantId == tenantId && SettingNames.Contains(x.Key))
                .Select(x => new { x.Id, x.Key, x.Value })
                .ToListAsync(ct))
            .OrderBy(x => x.Id)
            .GroupBy(x => x.Key)
            .ToDictionary(g => g.Key, g => g.First().Value);

        return Result<OnboardingStatusDto>.Ok(OnboardingSteps.Build(new OnboardingSteps.Facts(
            counts.GetValueOrDefault((short)Categories.Location), halls, counts.GetValueOrDefault((short)Categories.FundAndBank),
            products, colleagues, hasShift, counts.GetValueOrDefault((short)Categories.ProjectType),
            settings.ContainsKey(SettingKeys.InvoiceTaxEnabled), hasContract, hasInvoice,
            settings.GetValueOrDefault(SettingKeys.KavenegarApiKey), settings.GetValueOrDefault(SettingKeys.KavenegarSender),
            settings.GetValueOrDefault(SettingKeys.OnboardingAutoOpenStopped) == "1")));
    }
}
