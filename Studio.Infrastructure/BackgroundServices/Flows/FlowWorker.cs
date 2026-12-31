using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Flows;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.BackgroundServices.Flows;

/// <summary>Singleton hint between the save interceptor and the worker. A lost hint costs one poll interval, nothing more.</summary>
public sealed class FlowSignal : IFlowSignal
{
    private readonly SemaphoreSlim _wake = new(0, 1);

    public void Wake()
    {
        try
        {
            _wake.Release();
        }
        catch (SemaphoreFullException)
        {
            // already awake
        }
    }

    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken ct) => _wake.WaitAsync(timeout, ct);
}

/// <summary>
/// Runs the flows: a moment after a recorded change, and on a timer for whatever was missed. One instance at a time; each event
/// runs as its own studio in its own scope, and one failure never stops the others. A failed event is tried again later,
/// at most <c>FlowEvent.MaxAttempts</c> times.
/// </summary>
public sealed class FlowWorker(IServiceProvider sp, FlowSignal signal, ILogger<FlowWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(20);
    /// <summary>The hint comes after the save but before the commit of a longer transaction.</summary>
    private static readonly TimeSpan CommitDelay = TimeSpan.FromMilliseconds(500);
    private const int BatchSize = 100;
    private DateTime _nextCleanUp = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                await RunOnceAsync(stoppingToken);
                if (await signal.WaitAsync(Interval, stoppingToken))
                    await Task.Delay(CommitDelay, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            if ((await DueAsync(ct)).Count == 0)
                return;
            await using var instance = await WorkerInstanceLock.TryAcquireAsync(sp, "flows", logger, ct);
            if (instance == null)
                return; // another instance runs this round

            // Read again under the lock: the other instance may have just finished some.
            for (var due = await DueAsync(ct); due.Count > 0; due = due.Count < BatchSize ? [] : await DueAsync(ct))
            {
                var names = await TenantsAsync(due.Select(x => x.TenantId).Distinct().ToList(), ct);
                foreach (var (id, tenantId) in due)
                {
                    ct.ThrowIfCancellationRequested();
                    await RunEventAsync(id, tenantId, names.GetValueOrDefault(tenantId, ""), ct);
                }
            }

            if (DateTime.UtcNow >= _nextCleanUp)
            {
                _nextCleanUp = DateTime.UtcNow.AddHours(24);
                using var scope = sp.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IFlowStore>().CleanUpAsync(DateTime.UtcNow.AddDays(-30), ct);
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Flow round failed; retrying on the next round");
        }
    }

    private async Task RunEventAsync(long id, int tenantId, string tenantName, CancellationToken ct)
    {
        using var _ = TenantService.RunAs(new TenantContext { TenantId = tenantId, TenantName = tenantName });
        try
        {
            using var scope = sp.CreateScope(); // created inside the studio's scope: the context reads the studio when first used
            var result = await scope.ServiceProvider.GetRequiredService<FlowProcessor>().ProcessAsync(id, DateTime.UtcNow, ct);
            if (result.Success)
                return;
            logger.LogWarning("Flow event {FlowEventId} of tenant {TenantId} was not finished: {Message}", id, tenantId, result.Message);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Flow event {FlowEventId} of tenant {TenantId} failed", id, tenantId);
        }

        using var retry = sp.CreateScope();
        await retry.ServiceProvider.GetRequiredService<IFlowStore>().PostponeAsync(id, DateTime.UtcNow.AddMinutes(1), ct);
    }

    private async Task<List<(long Id, int TenantId)>> DueAsync(CancellationToken ct)
    {
        using var scope = sp.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IFlowStore>().DueAsync(DateTime.UtcNow, BatchSize, ct);
    }

    private async Task<Dictionary<int, string>> TenantsAsync(List<int> ids, CancellationToken ct)
    {
        using var scope = sp.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>().Tenants.AsNoTracking()
            .Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.BusinessName ?? x.FullName, ct);
    }
}
