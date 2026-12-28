using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities;

public class Notification : BaseEntity
{
    private Notification()
    {
        IsSms = true;
        SendAt = DateTime.Now;
    }
    public long? PersonId { get; set; }
    public Person Person { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }
    public long? TemplateId { get; set; }
    public NotificationTemplate NotificationTemplate { get; set; }
    public long? NotificationScheduleId { get; set; }
    public NotificationSchedule NotificationSchedule { get; set; }
    /// <summary>
    /// The greeted occasion (e.g. <c>child:12:m3</c>, <c>wedding:45:y1405</c>); a person gets one SMS per occasion, whatever
    /// day it is sent. Null for every other message.
    /// </summary>
    public string OccasionKey { get; set; }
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
    public int? OTPCode { get; set; }
    /// <summary>
    /// Verification attempts made against <see cref="OTPCode"/> (right or wrong). Incremented atomically by
    /// <c>IOtpChallengeStore.TryRegisterAttemptAsync</c>; once it reaches the limit the code can no longer be redeemed (SEC-A02).
    /// </summary>
    public int OTPVerifyAttempts { get; private set; }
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
    public static Notification ForOTP(
        int tenantId,
        string mobile,
        string text,
        long personId,
        int otpCode)
    {
        return new Notification
        {
            OTPCode = otpCode,
            Mobile = mobile,
            Text = text,
            TenantId = tenantId,
            PersonId = personId,
            CreatedById = personId
        };
    }

    public static Notification Full(
        int tenantId,
        string mobile,
        string text,
        long personId,
        long? templateId,
        long createdById,
        long? projectId,
        long? notificationScheduleId,
        long? invoiceId,
        long? scheduleId)
    {
        return new Notification
        {
            Text = text,
            Mobile = mobile,
            PersonId = personId,
            TemplateId = templateId,
            TenantId = tenantId,
            CreatedById = createdById,
            ProjectId = projectId,
            NotificationScheduleId = notificationScheduleId,
            InvoiceId = invoiceId,
            ScheduleId = scheduleId,
        };
    }

    public static Notification ForCancelSchedule(
        int tenantId,
        string mobile,
        string text,
        long personId,
        long scheduleId,
        long templateId)
    {
        return new Notification
        {
            Text = text,
            Mobile = mobile,
            PersonId = personId,
            TenantId = tenantId,
            ScheduleId = scheduleId,
            TemplateId = templateId
        };
    }

    public static Notification Public(
       int tenantId,
       string mobile,
       string text,
       long personId,
       long? templateId,
       long? createdById = 0)
    {
        return new Notification
        {
            TenantId = tenantId,
            Mobile = mobile,
            Text = text,
            PersonId = personId,
            TemplateId = templateId,
            CreatedById = createdById ?? 0
        };
    }

    public static Notification ForInvoice(
   int tenantId,
   string mobile,
   string text,
   long personId,
   long templateId,
   long invoiceId)
    {
        var notif = Public
        (
            tenantId: tenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            templateId: templateId
        );
        notif.InvoiceId = invoiceId;
        return notif;
    }

    public static Notification ForProject(
int tenantId,
string mobile,
string text,
long personId,
long? templateId,
long projectId)
    {
        var notif = Public
        (
            tenantId: tenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            templateId: templateId
        );
        notif.ProjectId = projectId;
        return notif;
    }


    public void SetFailed(string message)
    {
        ModifiedById = 1;
        FailedTime = DateTime.Now;
        FailedText = message;
    }
    public void SetSuccess(string messageId, decimal? cost)
    {
        ModifiedById = 1;
        SuccessId = messageId;
        SentTime = DateTime.Now;
        Cost = cost;
    }
}
