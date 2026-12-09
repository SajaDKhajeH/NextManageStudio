using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Infrastructure.BackgroundServices;

namespace Studio.Infrastructure.ReleaseNotes;

/// <summary>
/// Production only: copies the reviewed release notes from stage shortly after start-up (after migrations created the rows)
/// and then every few minutes. A failure leaves the current notes as they are and is retried on the next round.
/// </summary>
public sealed class ReleaseNoteSyncWorker(IServiceProvider sp, IOptions<ReleaseNoteSyncOptions> options,
    ILogger<ReleaseNoteSyncWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsReplica)
            return;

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

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(sp, "release-note-sync", logger, ct);
            if (instanceLock == null)
                return;

            using var scope = sp.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<ReleaseNoteSynchronizer>().SyncAsync(ct);
            if (!result.Success)
                logger.LogWarning("Release note sync failed: {Message}", result.Message);
            else if (result.Data.Updated > 0)
                logger.LogInformation("Release note sync updated {Updated} item(s)", result.Data.Updated);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Release note sync crashed; retrying on the next round");
        }
    }
}
