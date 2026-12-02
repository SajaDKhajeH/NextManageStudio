using Studio.Domain.Events;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEvent : IDomainEvent, INotification
{
    public long ScheduleId { get; set; }
    public long? PhotoTopicId { get; set; }
    public string CancelReasonTitle { get; set; }
    public long? FatherId { get; set; }
    public string FatherMobile { get; set; }
    public long? MotherId { get; set; }
    public string MotherMobile { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public DateTime OccurredOn { get; private set; }

    public CancelScheduleEvent()
    {
        OccurredOn = DateTime.Now;
    }
}
