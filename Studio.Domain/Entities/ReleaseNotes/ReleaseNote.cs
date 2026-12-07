using Studio.Domain.Enums;

namespace Studio.Domain.Entities.ReleaseNotes;

// Platform-wide data: every studio reads the same release notes. These types are deliberately NOT tenant-owned
// (no BaseEntity / ITenantOwned), so no tenant query filter or tenant write check applies to them.

/// <summary>One release day (Tehran calendar day); backend and frontend deploys of that day share it.</summary>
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
    public const int SourceCommitsMaxLength = 4000;

    public int Id { get; set; }
    public int ReleaseNoteId { get; set; }
    public ReleaseNote ReleaseNote { get; set; }
    public ReleaseNoteCategory Category { get; set; }
    public string Area { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public ReleaseNoteStatus Status { get; private set; } = ReleaseNoteStatus.Draft;
    public int SortOrder { get; set; }
    /// <summary>Repository and commit lines the text was generated from; shown to the editor only.</summary>
    public string SourceCommits { get; set; }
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

/// <summary>One processed commit range of one repository. The newest row per repository is the CI watermark.</summary>
public class ReleaseNoteBatch
{
    public const int RepoMaxLength = 20;
    public const int ShaMaxLength = 40;
    public const int GeneratorMaxLength = 30;

    public int Id { get; set; }
    public string Repo { get; set; }
    /// <summary>Empty for the first (baseline) batch.</summary>
    public string FromSha { get; set; }
    public string ToSha { get; set; }
    public string Generator { get; set; }
    public string CommitsJson { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
