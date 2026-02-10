using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Events;

internal class CreateOrUpdateProjectEvent : IDomainEvent, INotification
{
    public long ProjectId { get; set; }
    public string StartDate { get; set; }
    public bool IsStartDateChanged { get; set; }
    public bool HasNewBeneficiaries { get; set; }
    public bool IsCreate { get; set; }
    public DateTime OccurredOn { get; private set; }

    public CreateOrUpdateProjectEvent()
    {
        OccurredOn = DateTime.UtcNow;
    }
}
