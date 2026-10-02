using Studio.Domain.Events;

namespace Studio.Application.Features.Schedules.Events;

internal class CreateScheduleEvent : IDomainEvent, INotification
{
    public long ScheduleId { get; set; }
    public string TopicTitle { get; set; }
    public string FamilyTitle { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public long? FatherId { get; set; }
    public string FatherMobile { get; set; }
    public long? MotherId { get; set; }
    public string MotherMobile { get; set; }
    public bool IsReserv { get; set; }
    public DateTime OccurredOn { get; private set; }
    public bool IsTimeChangeEvent { get; set; }

    public CreateScheduleEvent()
    {
        OccurredOn = DateTime.Now;
    }
}