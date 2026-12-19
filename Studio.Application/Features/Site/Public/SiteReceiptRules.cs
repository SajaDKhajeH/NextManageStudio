using Studio.Application.Features.SupportTickets;

namespace Studio.Application.Features.Site.Public;

/// <summary>What the website accepts as a payment receipt. The type is read from the file's content, never its name or header.</summary>
public static class SiteReceiptRules
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const string Required = "تصویر رسید را بارگذاری کنید";
    public const string NotAllowed = "برای این روش پرداخت رسید لازم نیست";
    public const string Empty = "فایل رسید خالی است";
    public const string TooLarge = "حجم رسید بیشتر از ۵ مگابایت است";
    public const string BadType = "فقط فایل JPG، PNG، WEBP یا PDF پذیرفته می‌شود";

    /// <summary>The content type of an acceptable receipt, or the refusal.</summary>
    public static Result<string> Check(byte[] bytes)
    {
        if (bytes is null || bytes.Length == 0)
            return Result<string>.Invalid(Empty);
        if (bytes.Length > MaxBytes)
            return Result<string>.Invalid(TooLarge);
        var type = SupportTicketRules.ImageContentType(bytes) ?? (IsPdf(bytes) ? "application/pdf" : null);
        return type is null ? Result<string>.Invalid(BadType) : Result<string>.Ok(type);
    }

    private static bool IsPdf(ReadOnlySpan<byte> bytes) => bytes.Length >= 5 && bytes[..5].SequenceEqual("%PDF-"u8);
}
