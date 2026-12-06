namespace Studio.Application.Features.Notification.Commands.DeleteNotification;

public sealed class DeleteNotificationCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteNotificationCommand, Result>
{
    public async Task<Result> Handle(DeleteNotificationCommand request, CancellationToken ct)
    {
        if (request.Id <= 0)
            return Result.Invalid("شناسه پیامک معتبر نیست");

        // Tenant + soft-delete filters apply to uow.Notifications.
        var notification = await uow.Notifications.SingleOrDefaultAsync(x => x.Id == request.Id, ct);
        if (notification == null)
            return Result.NotFound("پیامک یافت نشد");

        // Same rule as the page: only failed (-1) or overdue-unsent (1) rows are deletable; a delivered
        // message (or one in the future) is part of the audit trail and must stay.
        if (!IsDeletable(notification, DateTime.Now))
            return Result.Conflict("فقط پیامک‌های ناموفق یا ارسال‌نشده قابل حذف هستند");

        uow.Notifications.Remove(notification);
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok() : Result.Failed(saved.Message);
    }

    internal static bool IsDeletable(Studio.Domain.Entities.Notification n, DateTime now)
        => n.SentTime == null && !n.Canceled && (n.FailedTime != null || n.SendAt < now);
}
