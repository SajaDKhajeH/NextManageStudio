using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.SupportTickets;

namespace Studio.Infrastructure.BackgroundServices;

/// <summary>Delivers new-report notices and, once an hour, purges the pictures of long-closed reports.</summary>
public sealed class SupportNoticeWorker(
    IServiceProvider sp,
    IOptionsMonitor<SupportTicketOptions> options,
    IHostEnvironment environment,
    ILogger<SupportNoticeWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
    private DateTime _lastPurgeUtc = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(Interval, stoppingToken);
                await RunOnceAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        if (!options.CurrentValue.Enabled)
            return;

        try
        {
            await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(sp, "support-notices", logger, ct);
            if (instanceLock == null)
                return;

            using var scope = sp.CreateScope();
            var now = DateTime.UtcNow;
            await scope.ServiceProvider.GetRequiredService<SupportNoticeDispatcher>()
                .RunAsync(now, string.IsNullOrWhiteSpace(options.CurrentValue.EnvironmentLabel)
                    ? environment.EnvironmentName
                    : options.CurrentValue.EnvironmentLabel, ct);

            if (now - _lastPurgeUtc >= TimeSpan.FromHours(1))
            {
                _lastPurgeUtc = now;
                var deleted = await scope.ServiceProvider.GetRequiredService<ISupportTicketStore>()
                    .PurgeAttachmentsAllTenantsAsync(now.AddDays(-Math.Max(1, options.CurrentValue.AttachmentRetentionDays)), ct);
                if (deleted > 0)
                    logger.LogInformation("Deleted {Count} attachments of long-closed support tickets", deleted);
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Support notice round failed; retrying on the next round");
        }
    }
}
