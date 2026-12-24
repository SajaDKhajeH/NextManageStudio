using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Public;

/// <summary>Who the booking is for, as the customer typed it. Nothing here is trusted; <see cref="SiteSubmissionRules"/> checks it.</summary>
public sealed record SiteChildInput(string FirstName, string LastName, string BirthDate, string Gender);

/// <summary>The person with the mobile: the parent of a child booking, or the one person of the other paths. <c>Gender</c> is <c>male</c> or <c>female</c> (father or mother, man or woman).</summary>
public sealed record SitePersonInput(string FirstName, string LastName, string BirthDate, string Gender, string Mobile);

public sealed record SiteSubmitData(
    Guid ClientRequestId, string HoldCode, string PaymentMethod, long? DiscoveryMethodId, SiteChildInput Child, SitePersonInput Parent,
    Guid? SampleId = null);

public sealed record CleanPerson(string FirstName, string LastName, string BirthDate, DateTime BirthDateMiladi, Gender Gender, string Mobile);

public sealed record CleanChild(string FirstName, string LastName, string BirthDate, DateTime BirthDateMiladi, Gender Gender);

public sealed record CleanPeople(CleanChild Child, CleanPerson Parent);

/// <summary>
/// The server-side form check for the booking path (the browser's check is only convenience). Names are 1 to 59 characters, the
/// dates are real and not in the future, the parent's mobile is the mobile proven by the session, and a path asks for exactly the
/// people it needs: a child path a child and a parent, every other path one person.
/// </summary>
public static class SiteSubmissionRules
{
    public const int NameMaxLength = Child.NameMaxLength;
    public const string InvalidName = "نام و نام خانوادگی باید بین ۱ تا ۵۹ حرف باشد و نباید شامل علامت‌های < یا > باشد";
    public const string InvalidBirthDate = "تاریخ تولد معتبر نیست";
    public const string InvalidGender = "جنسیت را انتخاب کنید";
    public const string ChildRequired = "اطلاعات کودک را وارد کنید";
    public const string ChildNotAllowed = "برای این نوع عکاسی اطلاعات کودک گرفته نمی‌شود";
    public const string ParentRequired = "اطلاعات فرد را وارد کنید";
    public const string MobileMismatch = "شماره موبایل با شماره تأییدشده یکی نیست";

    public static Result<CleanPeople> Check(BookingPatternKind pattern, SiteChildInput child, SitePersonInput parent, string sessionMobile, DateOnly today)
    {
        if (parent is null)
            return Result<CleanPeople>.Invalid(ParentRequired);

        var isChildPath = pattern == BookingPatternKind.Child;
        if (isChildPath && child is null)
            return Result<CleanPeople>.Invalid(ChildRequired);
        if (!isChildPath && child is not null)
            return Result<CleanPeople>.Invalid(ChildNotAllowed);

        CleanChild cleanChild = null;
        if (isChildPath)
        {
            var first = CleanName(child.FirstName);
            var last = CleanName(child.LastName);
            var birth = CleanBirthDate(child.BirthDate, today);
            var gender = ParseGender(child.Gender);
            if (first is null || last is null)
                return Result<CleanPeople>.Invalid(InvalidName);
            if (birth is null)
                return Result<CleanPeople>.Invalid(InvalidBirthDate);
            if (gender is null)
                return Result<CleanPeople>.Invalid(InvalidGender);
            cleanChild = new CleanChild(first, last, birth.Value.Text, birth.Value.Miladi, gender.Value);
        }

        var pFirst = CleanName(parent.FirstName);
        var pLast = CleanName(parent.LastName);
        var pBirth = CleanBirthDate(parent.BirthDate, today);
        var pGender = ParseGender(parent.Gender);
        var mobile = parent.Mobile?.NormalizeMobile();
        if (pFirst is null || pLast is null)
            return Result<CleanPeople>.Invalid(InvalidName);
        if (pBirth is null)
            return Result<CleanPeople>.Invalid(InvalidBirthDate);
        if (pGender is null)
            return Result<CleanPeople>.Invalid(InvalidGender);
        if (mobile is null || mobile != sessionMobile)
            return Result<CleanPeople>.Invalid(MobileMismatch);

        return Result<CleanPeople>.Ok(new CleanPeople(cleanChild,
            new CleanPerson(pFirst, pLast, pBirth.Value.Text, pBirth.Value.Miladi, pGender.Value, mobile)));
    }

    /// <summary>Trimmed, inner spaces collapsed, Arabic yeh/kaf made Persian; <c>null</c> when empty, too long, with control characters or angle brackets.</summary>
    public static string CleanName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;
        var cleaned = string.Join(' ', name.Replace('ي', 'ی').Replace('ك', 'ک').Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        if (cleaned.Length is 0 or > NameMaxLength || cleaned.Any(c => char.IsControl(c) || c is '<' or '>'))
            return null;
        return cleaned;
    }

    public static (string Text, DateTime Miladi)? CleanBirthDate(string date, DateOnly today)
    {
        var persian = new PersianDate(date);
        if (!persian.HasDate || !persian.IsValidDate)
            return null;
        var miladi = persian.MiladiDate.Value.Date;
        if (DateOnly.FromDateTime(miladi) > today || miladi.Year < 1900)
            return null;
        return (miladi.ToShamsi(), miladi);
    }

    public static Gender? ParseGender(string gender) => gender?.Trim().ToLowerInvariant() switch
    {
        "male" => Gender.Male,
        "female" => Gender.Female,
        _ => null
    };
}
