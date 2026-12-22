namespace Studio.Domain.Entities;

/// <summary>
/// The receipt a customer uploaded for a booking request. Private: kept in the database apart from the request (so listing
/// requests never reads the file) and shown only to staff who may review requests.
/// </summary>
public class BookingReceipt : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long BookingRequestId { get; set; }
    /// <summary>Read from the file's content: <c>image/jpeg</c>, <c>image/png</c>, <c>image/webp</c> or <c>application/pdf</c>.</summary>
    public string ContentType { get; set; }
    public int Size { get; set; }
    public byte[] Sha256 { get; set; }
    public byte[] Content { get; set; }
    public DateTime CreatedUtc { get; set; }
}
