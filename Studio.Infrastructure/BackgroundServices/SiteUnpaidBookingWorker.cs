using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.BackgroundServices;

/// <summary>
/// Settles website bookings that were left waiting for the gateway past their payment deadline (W2-11): payments the gateway
/// confirms are credited, the rest are cancelled with their own cause and without an SMS. Each booking runs as its own studio
/// (the gateways and the ledger read the studio of the request, which a background job does not have), in its own scope, one
/// instance at a time per studio, and one failure never stops the others.
/// </summary>
public sealed class SiteUnpaidBookingWorker(IServiceProvider sp, ILogger<SiteUnpaidBookingWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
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
                var now = DateTime.UtcNow;
                // Across studios on purpose: no request tenant exists here.
                due = (await uow.BookingRequests.IgnoreQueryFilters().AsNoTracking()
                        .Where(x => x.Status == BookingRequestStatus.AwaitingPayment && x.ExpiresUtc <= now)
                        .OrderBy(x => x.ExpiresUtc).Take(BatchSize)
                        .Select(x => new { x.Id, x.TenantId }).ToListAsync(ct))
                    .Select(x => (x.Id, x.TenantId)).ToList();
                var tenantIds = due.Select(x => x.TenantId).Distinct().ToList();
                names = await uow.Tenants.AsNoTracking().Where(x => tenantIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.BusinessName ?? x.FullName, ct);
            }

            foreach (var (id, tenantId) in due)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await using var instance = await WorkerInstanceLock.TryAcquireAsync(sp, $"site-unpaid:{tenantId}:{id}", logger, ct);
                    if (instance == null)
                        continue; // another instance has it

                    using var _ = TenantService.RunAs(new TenantContext { TenantId = tenantId, TenantName = names.GetValueOrDefault(tenantId, "") });
                    using var scope = sp.CreateScope(); // created inside the studio's scope: the context reads the studio when first used
                    var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ExpireSiteBookingCommand(id), ct);
                    if (!result.Success)
                        logger.LogWarning("Unpaid website booking {RequestId} of tenant {TenantId} was not settled: {Message}", id, tenantId, result.Message);
                    else if (result.Data)
                        logger.LogInformation("Unpaid website booking {RequestId} of tenant {TenantId} was cancelled", id, tenantId);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    logger.LogError(ex, "Settling website booking {RequestId} of tenant {TenantId} failed", id, tenantId);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Unpaid website booking round failed; retrying on the next round");
        }
    }
}
