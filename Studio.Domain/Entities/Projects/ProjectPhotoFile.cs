namespace Studio.Domain.Entities.Projects;

public enum PhotoDecision : byte
{
    None = 0,
    Approved = 1,
    /// <summary>The customer asked for a change; <see cref="ProjectPhotoFile.CustomerNote"/> says which.</summary>
    ChangesRequested = 2
}

/// <summary>
/// The light version of one photo of a project, on the studio's own host (<see cref="TenantStorage"/>), and what the
/// customer said about it. Deleted for good together with its files, so it stops counting against the studio's space.
/// </summary>
public class ProjectPhotoFile : ITenantOwned
{
    public const int CodeMaxLength = 100, NoteMaxLength = 500;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    /// <summary>The photo's code: the name of the uploaded file, unique in the project.</summary>
    public string Code { get; set; }
    /// <summary>Random name of the files on the host.</summary>
    public Guid Key { get; set; }
    public int Size { get; set; }
    public int ThumbSize { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    /// <summary>False until the files are on the host.</summary>
    public bool Ready { get; set; }
    /// <summary>Space held for an upload that is still running.</summary>
    public int ReservedBytes { get; set; }
    public DateTime? ReservedAtUtc { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public long UploadedById { get; set; }

    public PhotoDecision Decision { get; set; }
    public string CustomerNote { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public long? DecidedById { get; set; }
}
