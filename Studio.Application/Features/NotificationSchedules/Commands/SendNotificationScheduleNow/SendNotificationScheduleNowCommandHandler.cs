using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Notification;
using Studio.Domain.Entities;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.NotificationSchedules.Commands.SendNotificationScheduleNow;

public class SendNotificationScheduleNowCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService
) : IRequestHandler<SendNotificationScheduleNowCommand, Result>
{
    public async Task<Result> Handle(SendNotificationScheduleNowCommand request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var row = await uow.NotificationSchedules
            .IgnoreQueryFilters()
            .Include(x => x.Template)
            .SingleOrDefaultAsync(x => x.Id == request.Id && x.TenantId == tenantId && !x.Deleted, ct);
        if (row == null)
            return Result.NotFound("پیامکی با این شناسه یافت نشد!");
        if (row.SentAt != null)
            return Result.Conflict("این پیامک قبلاً پردازش شده است.");
        if (row.Canceled)
            return Result.Conflict("این پیامک لغو شده و قابل ارسال نیست.");
        if (row.SendAt < DateTime.Now)
            return Result.Conflict("پیام درصف ارسال است و به زودی ارسال خواهد شد");
        // ScheduleNotificationDelivery re-times appointment reminders from the appointment time on every run,
        // so moving SendAt would be undone and the reminder would not go out now.
        if (row.EntityName == nameof(Schedule) && row.Template?.Key == ScheduleReminder.ScheduleReminderKey)
            return Result.Invalid("زمان یادآوری نوبت بر اساس زمان نوبت محاسبه می‌شود و امکان ارسال فوری آن وجود ندارد.");

        row.SendNow(DateTime.Now);
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved;

        return NotificationConfig.IsValidTimeForSendNotification()
            ? Result.Ok("پیامک در صف ارسال فوری قرار گرفت و تا یک دقیقه دیگر ارسال می‌شود.")
            : Result.Ok("پیامک در صف ارسال فوری قرار گرفت؛ چون اکنون خارج از بازه ارسال (۹ تا ۲۲) است، ساعت ۹ صبح ارسال می‌شود.");
    }
}
