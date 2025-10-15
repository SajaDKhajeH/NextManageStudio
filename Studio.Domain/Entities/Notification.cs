using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities;

public class Notification : BaseEntity
{
    public long? PersonId { get; set; }
    public Person Person { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? TemplateId { get; set; }
    public NotificationTemplate NotificationTemplate { get; set; }
    public string Text { get; set; }
    public string Mobile { get; set; }
    public DateTime SendAt { get; set; }
    public DateTime? SentTime { get; set; }
    public string SuccessId { get; set; }
    public decimal? Cost { get; set; }
    public DateTime? FailedTime { get; set; }
    public string FailedText { get; set; }
    public bool IsSms { get; set; }
    public bool IsEmail { get; set; }
    public bool Canceled { get; set; }
    public long? CanceledById { get; set; }
    public DateTime? CanceledTime { get; set; }

    public Notification Clone()
    {
        return new Notification
        {
            CreatedById = CreatedById,
            CreationTime = CreationTime,
            Deleted = Deleted,
            DeletedById = DeletedById,
            DeletedTime = DeletedTime,
            Id = Id,
            IsEmail = IsEmail,
            IsSms = IsSms,
            ModifiedById = ModifiedById,
            ModifiedTime = ModifiedTime,
            PersonId = PersonId,
            SendAt = SendAt,
            TenantId = TenantId,
            Text = Text
        };
    }
}
