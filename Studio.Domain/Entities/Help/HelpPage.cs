namespace Studio.Domain.Entities.Help;

// Platform-wide data (same pattern as ReleaseNote): every studio reads the same tutorials, only a platform admin edits them.
// Deliberately NOT tenant-owned (no BaseEntity / ITenantOwned), so no tenant query filter or tenant write check applies.

public enum HelpVersionStatus : byte
{
    Draft = 0,
    Published = 1,
    /// <summary>A formerly published version; kept for history and "restore".</summary>
    Archived = 2
}

/// <summary>Who may read a tutorial: studio staff, platform admins (Panels/Admin pages) or customers (Panels/Customer pages).</summary>
public enum HelpAudience : byte
{
    Staff = 0,
    Platform = 1,
    Customer = 2
}

/// <summary>One tutorial page, identified by the staff page it explains (lower-case file name without extension, e.g. <c>manageproject</c>).</summary>
public class HelpPage
{
    public const int KeyMaxLength = 80;
    public const int TitleMaxLength = 200;
    public const int CategoryMaxLength = 60;

    public int Id { get; set; }
    public string PageKey { get; set; }
    public HelpAudience Audience { get; set; } = HelpAudience.Staff;
    public string Title { get; set; }
    public string Category { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// A version of a tutorial. Content (prerequisites, sections, tour steps, examples, FAQ, errors) is one sanitized JSON document so
/// that history, restore, export and import are atomic. Versions are append-only: restoring copies an old one into a new draft.
/// </summary>
public class HelpPageVersion
{
    public const int ContentMaxLength = 400_000;

    public int Id { get; set; }
    public int HelpPageId { get; set; }
    public HelpPage HelpPage { get; set; }
    public int VersionNo { get; set; }
    public HelpVersionStatus Status { get; set; }
    public string ContentJson { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByName { get; set; }
    public DateTime? ModifiedAtUtc { get; set; }
    public string ModifiedByName { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    /// <summary>Set when this version was made by restoring another one.</summary>
    public int? RestoredFromVersionNo { get; set; }
}

/// <summary>A screenshot uploaded by a platform admin. Stored in the database so it moves with export/import and needs no shared disk.</summary>
public class HelpImage
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public int Id { get; set; }
    public Guid Key { get; set; } = Guid.NewGuid();
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public byte[] Data { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedByName { get; set; }
}