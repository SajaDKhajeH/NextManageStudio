namespace Studio.Domain.Entities.Invoices;

/// <summary>
/// The studio's own invoice design (a JPG/PNG made by their designer) plus where each value is printed on it.
/// Exactly one row per tenant (unique index); uploading a new image replaces the picture in place.
/// </summary>
public class InvoiceTemplate : BaseEntity
{
    public byte[] ImageData { get; set; }
    public string ContentType { get; set; }
    public int ImageWidth { get; set; }
    public int ImageHeight { get; set; }
    /// <summary>A4 | A5</summary>
    public string PaperSize { get; set; }
    /// <summary>portrait | landscape</summary>
    public string Orientation { get; set; }
    /// <summary>Positions are fractions of the page, so they survive a new image of any resolution.</summary>
    public string LayoutJson { get; set; }
}
