using System;
using System.Data;
using System.Threading.Channels;
using Dapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;

namespace Studio.Infrastructure.BackgroundServices.Scheduling;

public sealed class BirthdayScheduler //: BackgroundService
{
    //private readonly IServiceProvider _sp;
    //private readonly ILogger<BirthdayScheduler> _logger;

    //public BirthdayScheduler(IServiceProvider sp, ILogger<BirthdayScheduler> logger)
    //{
    //    _sp = sp;
    //    _logger = logger;
    //}

    //protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    //{
    //    // برای دیباگ: دوره را کوتاه بگذار؛ در پروداکشن: 24 ساعت یا اجرای دقیق با Cron
    //    var period = TimeSpan.FromHours(24);
    //    var timer = new PeriodicTimer(period);

    //    // اجرای اولیه فوری برای دیباگ (اختیاری)
    //    await RunOnce(stoppingToken);

    //    while (await timer.WaitForNextTickAsync(stoppingToken))
    //    {
    //        await RunOnce(stoppingToken);
    //    }
    //}

    //private async Task RunOnce(CancellationToken ct)
    //{
    //    using var scope = _sp.CreateScope();
    //    var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();

    //    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
    //    // دریافت تِنَنت‌های فعال که Template تولد فعال دارند
    //    //var tenants = await uow.Tenants
    //    //    .Where(t => t.Active)
    //    //    .Select(t => new
    //    //    {
    //    //        t.Id,
    //    //        //t.TimeZoneId 
    //    //    }).ToListAsync(ct);

    //    var sql = "SELECT Id FROM base.Tenant WHERE Active=1";
    //    var db = scope.ServiceProvider.GetRequiredService<IDbConnection>();
    //    var tenantIds = (await db.QueryAsync<int>(sql)).ToArray();//never be async

    //    // Parallelism کنترل‌شده
    //    var throttler = new SemaphoreSlim(4); // مثلا همزمان 4 تِنَنت
    //    var tasks = tenantIds.Select(async t =>
    //    {
    //        await throttler.WaitAsync(ct);
    //        try
    //        {
    //            // تاریخ محلی تِنَنت
    //            //var timeZone = TimeZoneInfo.FindSystemTimeZoneById(t.TimeZoneId);
    //            //var nowLocal = TimeZoneInfo.ConvertTime(DateTime.UtcNow, timeZone);
    //            var nowLocal = DateTime.UtcNow;
    //            var jobDate = DateOnly.FromDateTime(nowLocal);

    //            var cmd = new Studio.Application.Features.Notification.Commands.QueueBirthdayGreetings.QueueBirthdayGreetingsCommand(JobDate: jobDate);
    //            uow.UseTenant(t);
    //            await mediator.Send(cmd, ct);
    //        }
    //        catch (Exception ex)
    //        {
    //            // ایزوله‌سازی خطا
    //            _logger.LogError(ex, "BirthdayScheduler failed for TenantId {TenantId}", t);
    //        }
    //        finally
    //        {
    //            throttler.Release();
    //        }
    //    });

    //    await Task.WhenAll(tasks);
    //}
}