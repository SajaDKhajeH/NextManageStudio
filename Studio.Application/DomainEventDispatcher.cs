using Microsoft.Extensions.Logging;
using Studio.Domain.Events;

namespace Studio.Application;

/// <summary>
/// Publishes domain events. Callers dispatch only after their transaction committed (MAJ-02), so the write has
/// happened: a failing event handler (SMS gateway, missing template, …) is logged and the remaining events still run —
/// it must not turn a committed write into a failure response, nor reach a rollback path (APP-204). Durable delivery
/// (outbox) is MAJ-02.
/// </summary>
public class DomainEventDispatcher(IMediator mediator, ILogger<DomainEventDispatcher> logger) : IDomainEventDispatcher
{
    public async Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct)
    {
        // Snapshot: a handler may add events to the same entity while we iterate.
        foreach (var domainEvent in domainEvents.ToList())
        {
            if (ct.IsCancellationRequested)
            {
                logger.LogWarning("Domain event {EventType} not dispatched: the request was cancelled after commit",
                    domainEvent.GetType().Name);
                continue;
            }

            try
            {
                await mediator.Publish(domainEvent, ct);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Domain event handler failed for {EventType}; the committed change is kept",
                    domainEvent.GetType().Name);
            }
        }
    }
}
