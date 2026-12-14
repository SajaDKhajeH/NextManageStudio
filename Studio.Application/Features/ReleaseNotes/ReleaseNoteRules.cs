namespace Studio.Application.Features.ReleaseNotes;

internal static class ReleaseNoteRules
{
    /// <summary>Serializes creation so a release day is created once.</summary>
    public const string Lock = "release-notes";

    /// <summary>Production copies its notes from stage; a local edit would be overwritten on the next sync.</summary>
    public const string ReplicaMessage = "به‌روزرسانی‌ها در محیط اصلی از مرحلهٔ آزمایشی (stage) دریافت می‌شوند؛ آن‌جا ویرایش کنید";

    // Iran has had no daylight saving time since 2022; a fixed offset does not depend on the server's time-zone data.
    private static readonly TimeSpan TehranOffset = new(3, 30, 0);

    public static DateTime TehranDate(DateTimeOffset instant) => instant.ToOffset(TehranOffset).Date;
}
