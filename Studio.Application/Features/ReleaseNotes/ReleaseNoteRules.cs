namespace Studio.Application.Features.ReleaseNotes;

internal static class ReleaseNoteRules
{
    /// <summary>Serializes ingestion so concurrent backend/frontend runs share one release day.</summary>
    public const string Lock = "release-notes";

    public static readonly string[] Repos = ["backend", "frontend"];

    // Iran has had no daylight saving time since 2022; a fixed offset does not depend on the server's time-zone data.
    private static readonly TimeSpan TehranOffset = new(3, 30, 0);

    public static DateTime TehranDate(DateTimeOffset instant) => instant.ToOffset(TehranOffset).Date;
}
