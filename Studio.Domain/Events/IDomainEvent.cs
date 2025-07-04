namespace Studio.Domain.Events;

public interface IDomainEvent
{
    DateTime OccurredOn { get; }
}