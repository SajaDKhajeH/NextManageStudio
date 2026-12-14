using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Surveys.Runtime;

namespace Studio.Infrastructure.BackgroundServices.Surveys;

/// <summary>
/// Survey runtime for every active tenant: turns committed status transitions into invitations. One instance at a time
/// (distributed lock); each tenant runs in its own scope so one failure never stops the others.
/// </summary>
public sealed class SurveyWorker(IServiceProvider sp, ILogger<SurveyWorker> logger) : BackgroundService
{
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                await RunAsync(stoppingToken);
                await Task.Delay(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // shutting down
        }
    }

    private async Task RunAsync(CancellationToken ct)
    {
        try
        {
            List<int> tenantIds;
            using (var scope = sp.CreateScope())
            {
                tenantIds = await scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>()
                    .Tenants.AsNoTracking().Where(t => t.Active).Select(t => t.Id).ToListAsync(ct);
            }
            if (tenantIds.Count == 0)
                return;

            await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(sp, "survey-runtime", logger, ct);
            if (instanceLock == null)
                return;

            foreach (var tenantId in tenantIds)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var scope = sp.CreateScope();
                    var built = await scope.ServiceProvider.GetRequiredService<SurveyInvitationBuilder>().RunAsync(tenantId, ct);
                    var sent = await scope.ServiceProvider.GetRequiredService<SurveyDispatchService>().RunAsync(tenantId, DateTime.UtcNow, ct);
                    if (sent.Sent + sent.Failed + sent.Cancelled + sent.Expired + sent.Reminded > 0)
                        logger.LogInformation("Survey dispatch for tenant {TenantId}: {Sent} sent, {Failed} failed, {Cancelled} cancelled, {Expired} expired, {Reminded} reminders",
                            tenantId, sent.Sent, sent.Failed, sent.Cancelled, sent.Expired, sent.Reminded);
                    var cases = await scope.ServiceProvider.GetRequiredService<SurveyFollowupService>().RunAsync(tenantId, DateTime.UtcNow, ct);
                    if (cases > 0)
                        logger.LogInformation("Survey follow-up cases for tenant {TenantId}: {Count} opened", tenantId, cases);
                    if (built.Created > 0)
                        logger.LogInformation("Survey invitations for tenant {TenantId}: {Created} created, {Skipped} skipped", tenantId, built.Created, built.Skipped);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    logger.LogError(ex, "Survey runtime failed for tenant {TenantId}", tenantId);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Survey runtime round failed; retrying on the next round");
        }
    }
}
