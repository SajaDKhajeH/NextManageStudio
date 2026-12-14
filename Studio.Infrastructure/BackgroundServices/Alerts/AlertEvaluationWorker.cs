using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Alerts.Notifications;

namespace Studio.Infrastructure.BackgroundServices.Alerts;

/// <summary>Singleton hint box between the save interceptor and the worker.</summary>
public sealed class AlertEvaluationSignal : IAlertEvaluationSignal
{
    private readonly ConcurrentDictionary<int, byte> _dirty = new();
    private readonly SemaphoreSlim _wake = new(0, int.MaxValue);

    public void MarkDirty(int tenantId)
    {
        if (_dirty.TryAdd(tenantId, 0))
            _wake.Release();
    }

    /// <summary>Waits for a hint; false when the timeout elapsed first.</summary>
    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken ct) => _wake.WaitAsync(timeout, ct);

    public List<int> TakeDirty()
    {
        var ids = _dirty.Keys.ToList();
        foreach (var id in ids)
            _dirty.TryRemove(id, out _);
        // Drain the surplus wake-ups of the tenants just taken.
        while (_wake.CurrentCount > 0 && _wake.Wait(0)) { }
        return ids;
    }
}

/// <summary>
/// When the next full sweep is due. Only a full sweep moves the deadline: hints of busy tenants must not postpone the sweep
/// that the quiet ones depend on. The first call is due.
/// </summary>
internal sealed class FullSweepSchedule(TimeSpan interval)
{
    private DateTime _next = DateTime.MinValue;

    public bool TakeIfDue(DateTime now)
    {
        if (now < _next)
            return false;
        _next = now + interval;
        return true;
    }

    /// <summary>Time left until the next full sweep, never negative.</summary>
    public TimeSpan Remaining(DateTime now) => _next > now ? _next - now : TimeSpan.Zero;
}

/// <summary>
/// Evaluates alerts for every active tenant: on a timer (full sweep) and shortly after a relevant change (hinted tenants only).
/// One instance at a time (distributed application lock); each tenant runs in its own scope and a failure never stops the others.
/// Idempotent — see <see cref="AlertEvaluationService"/>.
/// </summary>
public sealed class AlertEvaluationWorker(
    IServiceProvider sp, AlertEvaluationSignal signal, IOptions<AlertEvaluationOptions> options, ILogger<AlertEvaluationWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(45);
    private static readonly TimeSpan Debounce = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Alert evaluation worker is disabled by configuration");
            return;
        }

        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            var interval = TimeSpan.FromMinutes(options.Value.IntervalMinutes);
            var sweeps = new FullSweepSchedule(interval);
            while (!stoppingToken.IsCancellationRequested)
            {
                await RunAsync(sweeps.TakeIfDue(DateTime.UtcNow), stoppingToken);
                if (await signal.WaitAsync(sweeps.Remaining(DateTime.UtcNow), stoppingToken))
                    await Task.Delay(Debounce, stoppingToken); // let a burst of saves settle
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    private async Task RunAsync(bool full, CancellationToken ct)
    {
        List<int> tenantIds;
        try
        {
            var hinted = signal.TakeDirty();
            using (var scope = sp.CreateScope())
            {
                var active = await scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>()
                    .Tenants.AsNoTracking().Where(t => t.Active).Select(t => t.Id).ToListAsync(ct);
                tenantIds = full ? active : active.Where(hinted.Contains).ToList();
            }
            if (tenantIds.Count == 0)
                return;

            await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(sp, "alert-evaluation", logger, ct);
            if (instanceLock == null)
                return; // another instance runs this tick

            foreach (var tenantId in tenantIds)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var scope = sp.CreateScope();
                    var summary = await scope.ServiceProvider.GetRequiredService<AlertEvaluationService>()
                        .RunAsync(tenantId, DateTime.UtcNow, ct);
                    var delivery = await scope.ServiceProvider.GetRequiredService<AlertSmsDeliveryService>()
                        .RunAsync(tenantId, DateTime.UtcNow, ct);
                    if (delivery.Sent + delivery.Failed > 0)
                        logger.LogInformation("Alert SMS for tenant {TenantId}: {Sent} sent, {Deferred} deferred, {Skipped} skipped, {Failed} failed",
                            tenantId, delivery.Sent, delivery.Deferred, delivery.Skipped, delivery.Failed);
                    if (summary.Created + summary.Resolved + summary.Cancelled > 0)
                        logger.LogInformation(
                            "Alerts for tenant {TenantId}: {Created} created, {Updated} updated, {Resolved} resolved, {Cancelled} cancelled, {Skipped} skipped",
                            tenantId, summary.Created, summary.Updated, summary.Resolved, summary.Cancelled, summary.Skipped);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    logger.LogError(ex, "Alert evaluation failed for tenant {TenantId}", tenantId);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Alert evaluation round failed; retrying on the next round");
        }
    }
}
