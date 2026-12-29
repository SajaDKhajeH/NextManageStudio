using Studio.Shared.Constants;

namespace Studio.Application.Features.TenantFeatures;

public sealed record TenantFeatureDefinition(string Key, string Title, string Description);

/// <summary>
/// Every module the platform can switch per tenant; ManageTenants.aspx renders this list as it is. Staff roles are stored
/// in the same table but have their own list (<c>Features/Roles/Platform</c>).
/// </summary>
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
        new(TenantFeatureKeys.PhotoUpload, "آپلود عکس پروژه",
            "پرسنل نسخه سبک عکس‌ها را در صفحه پروژه آپلود می‌کنند تا مشتری در پنلش تأیید کند. پیش از استفاده، هاست جدای این آتلیه را در «فضای عکس» ثبت کنید. با غیرفعال کردن آن فقط آپلود تازه بسته می‌شود.")
    ];

    public static bool Contains(string key) => All.Any(x => x.Key == key);
}
