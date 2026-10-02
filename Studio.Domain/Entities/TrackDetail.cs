namespace Studio.Domain.Entities;

public class TrackDetail : BaseEntity
{
    public long TrackId { get; set; }
    public Track Track { get; set; }
    public string Desc { get; set; } = string.Empty;
    /// <summary>تاریخ پیگیری به صورت شمسی (مثال 1405/07/06)</summary>
    public string Date { get; set; } = string.Empty;
    public DateTime MiladiDate { get; set; }
    public string Time { get; set; } = string.Empty;
    /// <summary>تاریخ پیگیری بعدی به صورت شمسی؛ اگر پرونده نیازی به پیگیری بعدی ندارد خالی است</summary>
    public string NextDate { get; set; } = string.Empty;
    public DateTime? NextMiladiDate { get; set; }
    public string NextTime { get; set; } = string.Empty;
    public long? NextTrackById { get; set; }
    public User NextTrackBy { get; set; }
}
