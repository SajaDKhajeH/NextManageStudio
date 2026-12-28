using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Features.Families.Occasions;
using Studio.Application.Features.Notification;

namespace Studio.Infrastructure.BackgroundServices.Notifications;

public sealed class BirthdaySmsSenderWorker(
    IServiceProvider sp,
    ILogger<BirthdaySmsSenderWorker> logger) : BackgroundService
{
    private readonly IServiceProvider _sp = sp;
    private readonly ILogger<BirthdaySmsSenderWorker> _logger = logger;
    private DateTime? skipDay = null;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
#if DEBUG
        return;
#endif
        var delay = TimeSpan.FromHours(1);
        var consecutiveFailures = 0;
        await Task.Delay(delay, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!NotificationConfig.IsValidTimeForSendNotification())
                {
                    await Task.Delay(delay, stoppingToken);
                    continue;
                }

                if (skipDay.HasValue)
                {
                    if (skipDay.Value == DateTime.Now.Date)
                    {
                        await Task.Delay(delay, stoppingToken);
                        continue;
                    }
                }

                // INFRA-06: one instance per tick (overlapped recycling / second instance would send twice).
                await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(_sp, "birthday-sms", _logger, stoppingToken);
                if (instanceLock == null)
                {
                    await Task.Delay(delay, stoppingToken);
                    continue;
                }

                using var scope = _sp.CreateScope();
                var delivery = scope.ServiceProvider.GetRequiredService<OccasionSmsDelivery>();
                var totalCount = await delivery.SendDueAsync(DateTime.Now.Date, stoppingToken);

                if (totalCount == 0)
                {
                    skipDay = DateTime.Now.Date;
                }

                consecutiveFailures = 0;
                await Task.Delay(delay, stoppingToken);
                continue;

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // graceful shutdown
            }
            catch (Exception ex)
            {
                // INFRA-05: back off (5 min, 10, 20, … capped at the normal hourly delay) instead of retrying at once —
                // the loop used to spin during a DB outage or on a persistent bad row.
                consecutiveFailures++;
                var backoff = TimeSpan.FromMinutes(Math.Min(delay.TotalMinutes, 5 * Math.Pow(2, Math.Min(consecutiveFailures - 1, 10))));
                _logger.LogError(ex, "BirthdaySmsSenderWorker loop error ({Failures} in a row); retrying in {Backoff}",
                    consecutiveFailures, backoff);
                try
                {
                    await Task.Delay(backoff, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // graceful shutdown
                }
            }
        }
    }
}
