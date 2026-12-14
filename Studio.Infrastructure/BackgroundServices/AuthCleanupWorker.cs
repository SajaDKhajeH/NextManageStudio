using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Features.Authentication;

namespace Studio.Infrastructure.BackgroundServices;

/// <summary>
/// Runs <see cref="AuthDataCleanup"/> for every tenant, inactive ones included. One instance per tenant at a time
/// (application lock); each tenant has its own scope and a failure never stops the others.
/// </summary>
public sealed class AuthCleanupWorker(
    IServiceProvider sp,
    IOptionsMonitor<AuthCleanupOptions> options,
    ILogger<AuthCleanupWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                await RunOnceAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromHours(options.CurrentValue.IntervalHours), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    public async Task RunOnceAsync(CancellationToken ct)
    {
        if (!options.CurrentValue.Enabled)
            return;

        try
        {
            List<int> tenantIds;
            using (var scope = sp.CreateScope())
            {
                tenantIds = await scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>()
                    .Tenants.AsNoTracking().Select(x => x.Id).ToListAsync(ct);
            }

            foreach (var tenantId in tenantIds)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    await using var tenantLock = await WorkerInstanceLock.TryAcquireAsync(sp, $"auth-cleanup:{tenantId}", logger, ct);
                    if (tenantLock == null)
                        continue; // another instance is cleaning this tenant

                    using var scope = sp.CreateScope();
                    var deleted = await scope.ServiceProvider.GetRequiredService<AuthDataCleanup>()
                        .RunAsync(tenantId, DateTime.UtcNow, ct);
                    if (deleted.Values.Sum() > 0)
                        logger.LogInformation("Authentication cleanup of tenant {TenantId} deleted {Deleted}",
                            tenantId, string.Join(", ", deleted.Where(x => x.Value > 0).Select(x => $"{x.Key}: {x.Value}")));
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    logger.LogError(ex, "Authentication cleanup failed for tenant {TenantId}", tenantId);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Authentication cleanup round failed; retrying on the next round");
        }
    }
}
