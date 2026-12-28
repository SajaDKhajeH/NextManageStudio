using Studio.Shared.Constants;

namespace Studio.Application.Features.TenantFeatures;

public sealed record TenantFeatureDefinition(string Key, string Title, string Description);

/// <summary>Every module the platform can switch per tenant; ManageTenants.aspx renders this list as it is.</summary>
public static class TenantFeatureCatalog
{
    public static readonly IReadOnlyList<TenantFeatureDefinition> All =
    [
        new(TenantFeatureKeys.Survey, "نظرسنجی و رضایت مشتری",
            "پرسشنامه‌ها، قوانین ارسال، پاسخ‌ها و گزارش‌ها. پس از فعال‌سازی، مدیر آتلیه باید نظرسنجی را در تنظیمات مجموعه روشن کند."),
        new(TenantFeatureKeys.Loyalty, "باشگاه مشتریان",
            "اعضا، معرف‌ها، کمپین‌ها و اعتبار مشتریان. اگر آتلیه قبلاً باشگاه را روشن کرده باشد همان وضعیت برمی‌گردد؛ در غیر این صورت مدیر آتلیه باید آن را در تنظیمات مجموعه روشن کند."),
        new(TenantFeatureKeys.BookingWebsite, "وب‌سایت نوبت‌دهی",
            "سایت رزرو آنلاین برای مشتریان آتلیه، روی دامنه وب‌سایت خود آتلیه. با غیرفعال کردن آن، سایت دیگر نوبت نمی‌گیرد."),
        new(TenantFeatureKeys.StaffPay, "حقوق و پورسانت پرسنل",
            "نرخ هر نقش (حقوق ثابت، مبلغ هر واحد کار یا درصد) و حساب ماهانهٔ هر نفر. فعلاً آزمایشی است: چیزی تأیید یا پرداخت نمی‌شود. فقط مدیر مجموعه آن را می‌بیند."),
        Role(Domain.Enums.Roles.Reservation, "رزرواسیون"),
        Role(Domain.Enums.Roles.Reception, "پذیرش"),
        Role(Domain.Enums.Roles.PhotoSelection, "انتخاب عکس"),
        Role(Domain.Enums.Roles.Helishot, "هلی شات - fpv"),
        Role(Domain.Enums.Roles.Crane, "کرین"),
        Role(Domain.Enums.Roles.PhotographerInHospital, "عکاس بیمارستان")
    ];

    private static TenantFeatureDefinition Role(Domain.Enums.Roles role, string title)
        => new(TenantFeatureKeys.ForRole(role.ToString()), $"نقش «{title}»",
            "با فعال شدن، آتلیه می‌تواند این نقش را به پرسنل بدهد. با غیرفعال کردن آن، نقش به فرد تازه‌ای داده نمی‌شود و ستون آن در تیم پروژه پنهان می‌شود، اما سابقه ثبت‌شده باقی می‌ماند.");

    public static bool Contains(string key) => All.Any(x => x.Key == key);
}
