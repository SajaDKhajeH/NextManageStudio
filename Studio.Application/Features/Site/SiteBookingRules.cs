using Studio.Domain.Entities;

namespace Studio.Application.Features.Site;

/// <summary>
/// What of the studio's website settings a customer may see. An incomplete setting is simply not offered: it is hidden on
/// the site and reported in the panel, never shown half-configured. The public bootstrap (phase 2) must use these rules.
/// </summary>
public static class SiteBookingRules
{
    public const string SlotLengthOutOfRange = "طول نوبت باید بین ۱۰ تا ۴۸۰ دقیقه باشد";
    public const string NotAProjectType = "فقط نوع پروژه را می‌شود برای سایت تنظیم کرد";
    public const string NotAHall = "فقط سالن را می‌شود برای نوبت‌گیری سایت تنظیم کرد";
    public const string PatternMustBelongToStudio = "الگوی انتخاب‌شده معتبر نیست";

    /// <summary>
    /// The path a booking for this type in this hall follows: the hall's own choice if it has one, else the type's.
    /// <c>null</c> when none is usable (missing or switched off).
    /// </summary>
    public static BookingPattern EffectivePattern(SiteTopic topic, HallTopic hallTopic, IReadOnlyDictionary<long, BookingPattern> patterns)
    {
        var id = hallTopic?.PatternOverrideId ?? topic?.PatternId;
        return id is { } key && patterns.TryGetValue(key, out var pattern) && pattern.Active ? pattern : null;
    }

    /// <summary>The type appears on the site: shown by the studio and with a usable default path.</summary>
    public static bool IsTopicOffered(SiteTopic topic, IReadOnlyDictionary<long, BookingPattern> patterns)
        => topic is { Shown: true } && EffectivePattern(topic, null, patterns) is not null;

    /// <summary>The hall can be booked for the type: the type is offered, the row is active and its own path (if any) is usable.</summary>
    public static bool IsHallOffered(SiteTopic topic, HallTopic hallTopic, IReadOnlyDictionary<long, BookingPattern> patterns)
        => hallTopic is { Active: true }
           && IsTopicOffered(topic, patterns)
           && EffectivePattern(topic, hallTopic, patterns) is not null;

    public static Result CheckSlotMinutes(int? minutes)
        => minutes is null or >= HallTopic.MinSlotMinutes and <= HallTopic.MaxSlotMinutes ? Result.Ok() : Result.Invalid(SlotLengthOutOfRange);

    /// <summary>Items of other categories (or another studio's) cannot be used as a project type.</summary>
    public static Result CheckProjectType(Item item)
        => item is { CategoryId: (short)Domain.Enums.Categories.ProjectType } ? Result.Ok() : Result.Invalid(NotAProjectType);

    public const string NotALocation = "فقط شعبه را می‌شود برای سایت تنظیم کرد";
    public const string LocationTextRequired = "شهر و آدرس شعبه را وارد کنید";

    public static Result CheckLocation(Item item)
        => item is { CategoryId: (short)Domain.Enums.Categories.Location } ? Result.Ok() : Result.Invalid(NotALocation);

    /// <summary>A branch is shown to customers only with both a city and an address.</summary>
    public static bool IsLocationComplete(LocationProfile profile)
        => profile is not null && !string.IsNullOrWhiteSpace(profile.City) && !string.IsNullOrWhiteSpace(profile.Address);

    public static Result CheckLocationText(string city, string address)
        => string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(address)
            ? Result.Invalid(LocationTextRequired)
            : city.Trim().Length > LocationProfile.CityMaxLength || address.Trim().Length > LocationProfile.AddressMaxLength
                ? Result.Invalid("متن شهر یا آدرس بیش از حد طولانی است")
                : Result.Ok();

    public static Result CheckHall(Item item)
        => item is { CategoryId: (short)Domain.Enums.Categories.Hall } ? Result.Ok() : Result.Invalid(NotAHall);
}
