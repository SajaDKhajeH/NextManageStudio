using Studio.Domain.Events;

namespace Studio.Application.Features.Projects.Events;

/// <summary>Raised after a project was marked "finished unsuccessfully" and committed.</summary>
internal sealed class FailedProjectEvent : IDomainEvent, INotification
{
    public long ProjectId { get; init; }
    public long? FailedReasonId { get; init; }
    public string FamilyTitle { get; init; }
    public DateTime OccurredOn { get; } = DateTime.Now;
}
