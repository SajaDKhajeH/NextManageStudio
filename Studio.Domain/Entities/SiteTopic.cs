namespace Studio.Domain.Entities;

/// <summary>
/// How one project type (<see cref="Item"/> of category ProjectType, the same one <c>Schedule.PhotoTopicId</c> points at)
/// appears on the booking website. No row, or no usable pattern, means the type is not shown there.
/// </summary>
public class SiteTopic : ITenantOwned
{
    public const int DescriptionMaxLength = 500;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The project type.</summary>
    public long ItemId { get; set; }
    public bool Shown { get; set; }
    public short SortOrder { get; set; }
    public string Description { get; set; }
    /// <summary>The studio's default booking path for this type; <c>null</c> until chosen.</summary>
    public long? PatternId { get; set; }
    public BookingPattern Pattern { get; set; }
}

/// <summary>An image of the booking website, kept in the database. Served by its unguessable <see cref="PublicId"/>.</summary>
public class SiteMedia : ITenantOwned
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public const int MaxSamplesPerTopic = 12;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The address of the image on the site (browsers send no Origin for images, so this replaces it).</summary>
    public Guid PublicId { get; set; }
    public SiteMediaPurpose Purpose { get; set; }
    /// <summary>The project type a sample belongs to; <c>null</c> for the logo.</summary>
    public long? SiteTopicId { get; set; }
    public SiteTopic Topic { get; set; }
    public short SortOrder { get; set; }
    /// <summary>Read from the file's content, never from its name or the upload header.</summary>
    public string ContentType { get; set; }
    public int Size { get; set; }
    public byte[] Content { get; set; }
    public DateTime CreatedUtc { get; set; }
}

public enum SiteMediaPurpose : byte
{
    Logo = 1,
    Sample = 2,
    /// <summary>A sample the studio removed while a request still points at it: kept for staff, never shown on the site.</summary>
    Retired = 3
}
