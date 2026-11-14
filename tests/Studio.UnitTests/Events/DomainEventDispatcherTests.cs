using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application;
using Studio.Domain.Events;

namespace Studio.UnitTests.Events;

/// <summary>APP-204: a failing post-commit handler is logged, not turned into a failure; later events still run.</summary>
public class DomainEventDispatcherTests
{
    [Fact]
    public async Task Handler_failure_does_not_escape_and_later_events_still_run()
    {
        var mediator = new FakeMediator(failFirst: true);
        var dispatcher = new DomainEventDispatcher(mediator, NullLogger<DomainEventDispatcher>.Instance);

        await dispatcher.DispatchEventsAsync([new TestEvent(), new TestEvent()], CancellationToken.None);

        Assert.Equal(2, mediator.Published);
    }

    private sealed class TestEvent : IDomainEvent, INotification
    {
        public DateTime OccurredOn { get; } = DateTime.UtcNow;
    }

    private sealed class FakeMediator(bool failFirst) : IMediator
    {
        public int Published { get; private set; }

        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            Published++;
            return failFirst && Published == 1
                ? Task.FromException(new InvalidOperationException("Sequence contains no elements"))
                : Task.CompletedTask;
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification => Publish((object)notification, cancellationToken);

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
