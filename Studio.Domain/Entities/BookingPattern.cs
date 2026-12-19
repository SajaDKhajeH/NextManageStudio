namespace Studio.Domain.Entities;

/// <summary>
/// One of the four fixed booking-form paths of the website, for one studio. The paths themselves (which people are asked
/// for) are fixed by <see cref="BookingPatternKind"/>; the studio only picks which project type uses which path and may rename it.
/// </summary>
public class BookingPattern : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public BookingPatternKind Kind { get; set; }
    /// <summary>Display name, shown to staff and customers.</summary>
    public string Title { get; set; }
    public bool Active { get; set; } = true;
}

/// <summary>The fixed booking-form paths. Keys match <c>frontend/assets/js/components/booking-patterns.js</c>.</summary>
public enum BookingPatternKind : byte
{
    /// <summary>Child (name, last name, birth date, gender) + father or mother with mobile.</summary>
    Child = 1,
    /// <summary>One person, man or woman by the customer's choice, with mobile.</summary>
    Family = 2,
    /// <summary>Same as <see cref="Family"/> (the wireframe calls it <c>pregnancy</c>).</summary>
    Maternity = 3,
    /// <summary>One person, gender chosen, with mobile.</summary>
    Portrait = 4
}

public static class BookingPatternKinds
{
    public static readonly BookingPatternKind[] All = [BookingPatternKind.Child, BookingPatternKind.Family, BookingPatternKind.Maternity, BookingPatternKind.Portrait];

    /// <summary>The key the panel and the site use (<c>child</c>, <c>family</c>, <c>maternity</c>, <c>portrait</c>).</summary>
    public static string Key(BookingPatternKind kind) => kind switch
    {
        BookingPatternKind.Child => "child",
        BookingPatternKind.Family => "family",
        BookingPatternKind.Maternity => "maternity",
        BookingPatternKind.Portrait => "portrait",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>Default display name of a path.</summary>
    public static string DefaultTitle(BookingPatternKind kind) => kind switch
    {
        BookingPatternKind.Child => "کودک و نوزاد",
        BookingPatternKind.Family => "خانوادگی",
        BookingPatternKind.Maternity => "بارداری",
        BookingPatternKind.Portrait => "فردی و پرتره",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
