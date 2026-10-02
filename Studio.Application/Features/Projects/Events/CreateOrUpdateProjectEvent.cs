using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Events;

internal class CreateOrUpdateProjectEvent : IDomainEvent, INotification
{
    public long ProjectId { get; set; }
    public List<ProjectStartDateChangesEvent> ProjectStartDates { get; set; }
    public bool IsBeneficiariesChanged { get; set; }
    public bool IsCreate { get; set; }
    public DateTime OccurredOn { get; private set; }

    public CreateOrUpdateProjectEvent()
    {
        OccurredOn = DateTime.Now;
    }
}
internal class ProjectStartDateChangesEvent
{
    public string StartDate { get; set; }
    public bool IsStartDateChanged { get; set; }
}
