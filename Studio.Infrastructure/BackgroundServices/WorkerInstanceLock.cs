using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;

namespace Studio.Infrastructure.BackgroundServices;

/// <summary>
/// "Only one instance runs this tick" (INFRA-06): an sp_getapplock held by an otherwise idle transaction on its own
/// connection for the duration of the tick. IIS overlapped recycling or a second instance waits for the lock timeout,
/// gives up and skips the tick instead of sending the same SMS twice.
/// </summary>
internal sealed class WorkerInstanceLock : IAsyncDisposable
{
    private readonly IServiceScope _scope;
    private readonly IDbContextTransaction _transaction;

    private WorkerInstanceLock(IServiceScope scope, IDbContextTransaction transaction)
    {
        _scope = scope;
        _transaction = transaction;
    }

    /// <returns>The held lock, or null when another instance holds it.</returns>
    public static async Task<WorkerInstanceLock?> TryAcquireAsync(IServiceProvider services, string name, ILogger logger, CancellationToken ct)
        => await TryAcquireResourceAsync(services, $"worker:{name}", logger, ct);

    /// <summary>Holds a shared business resource on a separate connection; delivery saves remain durable.</summary>
    public static async Task<WorkerInstanceLock?> TryAcquireResourceAsync(IServiceProvider services, string resource, ILogger logger, CancellationToken ct)
    {
        var scope = services.CreateScope();
        IDbContextTransaction? transaction = null;
        try
        {
            var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
            transaction = await uow.BeginTransactionAsync(ct);
            await uow.AcquireExclusiveLockAsync(resource, ct);
            return new WorkerInstanceLock(scope, transaction);
        }
        catch (TimeoutException)
        {
            logger.LogInformation("Resource {Resource}: another operation holds the lock; skipping this tick", resource);
            if (transaction != null) await transaction.DisposeAsync();
            scope.Dispose();
            return null;
        }
        catch
        {
            if (transaction != null) await transaction.DisposeAsync();
            scope.Dispose();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.DisposeAsync(); // rolls back the empty transaction → releases the lock
        _scope.Dispose();
    }
}
