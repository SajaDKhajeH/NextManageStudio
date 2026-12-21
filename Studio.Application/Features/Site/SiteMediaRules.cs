using Studio.Application.Features.SupportTickets;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Site;

/// <summary>What the booking website accepts as an image. The type comes from the file's content only.</summary>
public static class SiteMediaRules
{
    public const string Empty = "فایل تصویر خالی است";
    public const string TooLarge = "حجم تصویر بیشتر از ۲ مگابایت است";
    public const string NotAnImage = "فقط تصویر JPG، PNG یا WEBP پذیرفته می‌شود";
    public const string TooManySamples = "برای هر نوع عکاسی حداکثر ۱۲ نمونه‌کار می‌شود گذاشت";

    /// <summary>The content type of an acceptable image, or the refusal.</summary>
    public static Result<string> Check(byte[] bytes)
    {
        if (bytes is null || bytes.Length == 0)
            return Result<string>.Invalid(Empty);
        if (bytes.Length > SiteMedia.MaxBytes)
            return Result<string>.Invalid(TooLarge);

        var type = SupportTicketRules.ImageContentType(bytes);
        return type is null ? Result<string>.Invalid(NotAnImage) : Result<string>.Ok(type);
    }

    public static Result CheckSampleCount(int existing)
        => existing >= SiteMedia.MaxSamplesPerTopic ? Result.Invalid(TooManySamples) : Result.Ok();

    /// <summary>
    /// Removing a sample a request points at only retires it, so staff still see the photo the customer chose; anything else
    /// (a logo, a sample nobody chose) is deleted.
    /// </summary>
    public static bool RetiresInsteadOfDelete(SiteMediaPurpose purpose, bool chosenByARequest)
        => purpose == SiteMediaPurpose.Sample && chosenByARequest;
}

/// <summary>The one sample photo a customer may pick with a booking.</summary>
public static class SiteSampleChoice
{
    public const string Unavailable = "نمونه‌کار انتخاب‌شده دیگر در دسترس نیست. لطفاً دوباره انتخاب کنید یا بدون آن ادامه دهید";

    /// <summary>The appointment's note: the photographer sees on the calendar that the customer picked a model.</summary>
    public static string ScheduleDescription(string trackingCode, bool hasSample)
        => $"ثبت از وب‌سایت · کد پیگیری {trackingCode}" + (hasSample ? " · مدل انتخابی دارد (در «درخواست‌های سایت»)" : "");
}
