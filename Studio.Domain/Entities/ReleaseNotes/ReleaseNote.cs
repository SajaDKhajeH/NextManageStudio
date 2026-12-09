using Studio.Domain.Enums;

namespace Studio.Domain.Entities.ReleaseNotes;

// Platform-wide data: every studio reads the same release notes. These types are deliberately NOT tenant-owned
// (no BaseEntity / ITenantOwned), so no tenant query filter or tenant write check applies to them.

/// <summary>One release day (Tehran calendar day) and its items.</summary>
public class ReleaseNote
{
    public int Id { get; set; }
    public DateTime ReleaseDate { get; set; }
}

public class ReleaseNoteItem
{
    public const int AreaMaxLength = 50;
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    public int Id { get; set; }
    /// <summary>Same item in every environment: stage edits the text, production copies it by this key.</summary>
    public Guid Key { get; set; } = Guid.NewGuid();
    public int ReleaseNoteId { get; set; }
    public ReleaseNote ReleaseNote { get; set; }
    public ReleaseNoteCategory Category { get; set; }
    public string Area { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public ReleaseNoteStatus Status { get; private set; } = ReleaseNoteStatus.Draft;
    public int SortOrder { get; set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public DateTime? ModifiedAtUtc { get; set; }
    public int? ModifiedByTenantId { get; set; }
    public long? ModifiedByUserId { get; set; }

    public void SetStatus(ReleaseNoteStatus status, DateTime nowUtc)
    {
        if (status == Status)
            return;
        Status = status;
        PublishedAtUtc = status == ReleaseNoteStatus.Published ? nowUtc : null;
    }
}
