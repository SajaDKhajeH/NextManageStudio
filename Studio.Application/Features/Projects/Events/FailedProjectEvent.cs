using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Events;

internal class FailedProjectEvent : IDomainEvent, INotification
{
    public long ProjectId { get; set; }
    public long? FailedReasonId { get; set; }
    public string FamilyTitle { get; set; }
    public DateTime OccurredOn { get; private set; }

    public FailedProjectEvent()
    {
        OccurredOn = DateTime.Now;
    }
}
