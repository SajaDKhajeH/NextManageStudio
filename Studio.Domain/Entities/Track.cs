namespace Studio.Domain.Entities;

public class Track : BaseEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long TypeId { get; set; }
    public Item Type { get; set; }
    public bool IsCaseClosed { get; set; }
    public bool CloseSuccess { get; set; }
    public long? CloseReasonId { get; set; }
    public Item CloseReason { get; set; }
    public DateTime? ClosedTime { get; set; }
    public long? ClosedById { get; set; }
    public User ClosedBy { get; set; }

    public virtual ICollection<TrackDetail> Details { get; set; } = new List<TrackDetail>();
}
