using Studio.Domain.Events;

namespace Studio.Application.Features.Schedules.Events;

internal class CancelScheduleEvent : IDomainEvent, INotification
{
    public Guid? CancelReasonId { get; set; }
    public string FamilyTitle { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public DateTime OccurredOn { get; private set; }

    public CancelScheduleEvent()
    {
        OccurredOn = DateTime.UtcNow;
    }
}
