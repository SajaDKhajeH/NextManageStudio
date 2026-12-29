namespace Studio.Domain.Entities;

/// <summary>
/// The FTP host that keeps one studio's project photos, and how much of it the studio may use. Written only by a
/// platform admin. No row = the studio has no place for photos.
/// </summary>
public class TenantStorage : ITenantOwned
{
    public const int HostMaxLength = 200, UserNameMaxLength = 100, FolderMaxLength = 200;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public string Host { get; set; }
    public int Port { get; set; }
    public string UserName { get; set; }
    /// <summary>Encrypted; never leaves the server.</summary>
    public string PasswordProtected { get; set; }
    /// <summary>Folder on the host, without slashes at the ends; empty = where the account starts.</summary>
    public string Folder { get; set; }
    public bool UseTls { get; set; }
    /// <summary>All files of the studio together.</summary>
    public long QuotaBytes { get; set; }
    /// <summary>One photo.</summary>
    public int MaxPhotoBytes { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
