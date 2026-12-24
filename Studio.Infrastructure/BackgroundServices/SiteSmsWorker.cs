using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Site;
using Studio.Domain.Entities;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.BackgroundServices;

/// <summary>
/// Sends the website's own SMS (W5-01) from the outbox that bookings write in their own transaction. Each row runs as its own
/// studio in its own scope, one instance at a time, and one failure never stops the others; failed sends are retried with a growing
/// wait and given up after <see cref="SiteSmsOutbox.MaxAttempts"/> tries.
/// </summary>
public sealed class SiteSmsWorker(IServiceProvider sp, ILogger<SiteSmsWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(100);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
    private const int BatchSize = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                await RunOnceAsync(stoppingToken);
                await Task.Delay(Interval, stoppingToken);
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
            List<(long Id, int TenantId)> due;
            Dictionary<int, string> names;
            using (var scope = sp.CreateScope())
            {
                var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
                // Across studios on purpose: no request tenant exists here. Backoff is checked again by the command.
                due = (await uow.SiteSmsOutbox.IgnoreQueryFilters().AsNoTracking()
                        .Where(x => x.SentUtc == null && !x.Canceled && x.Attempts < SiteSmsOutbox.MaxAttempts)
                        .OrderBy(x => x.CreatedUtc).Take(BatchSize).Select(x => new { x.Id, x.TenantId }).ToListAsync(ct))
                    .Select(x => (x.Id, x.TenantId)).ToList();
                var tenantIds = due.Select(x => x.TenantId).Distinct().ToList();
                names = await uow.Tenants.AsNoTracking().Where(x => tenantIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.BusinessName ?? x.FullName, ct);
            }

            foreach (var (id, tenantId) in due)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await using var instance = await WorkerInstanceLock.TryAcquireAsync(sp, $"site-sms:{tenantId}:{id}", logger, ct);
                    if (instance == null)
                        continue;

                    using var _ = TenantService.RunAs(new TenantContext { TenantId = tenantId, TenantName = names.GetValueOrDefault(tenantId, "") });
                    using var scope = sp.CreateScope();
                    var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new DeliverSiteSmsCommand(id), ct);
                    if (!result.Success)
                        logger.LogWarning("Website SMS {OutboxId} of tenant {TenantId} could not be processed: {Message}", id, tenantId, result.Message);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    logger.LogError(ex, "Sending website SMS {OutboxId} of tenant {TenantId} failed", id, tenantId);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Website SMS round failed; retrying on the next round");
        }
    }
}
