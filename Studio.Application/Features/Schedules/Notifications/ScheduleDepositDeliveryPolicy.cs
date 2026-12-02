using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Schedules.Notifications;

public static class ScheduleDepositDeliveryPolicy
{
    /// <summary>New expiry jobs can cancel a booking only after their own recipient actually received its payment link.</summary>
    public static Task<bool> CanExpireAsync(IStudioUnitOfWork uow, NotificationSchedule expiry, CancellationToken ct)
        => !expiry.OperationId.HasValue ? Task.FromResult(true) : uow.Notifications.AnyAsync(x =>
            x.TenantId == expiry.TenantId && x.ScheduleId == expiry.EntityId && x.PersonId == expiry.PersonId
            && x.SentTime != null && x.NotificationSchedule.OperationId == expiry.OperationId
            && (x.NotificationTemplate.Key == PayUrl.SchedulePayUrlKey
                || x.NotificationTemplate.Key == NotificationTemplateKeys.DepositPaymentReminder), ct);
}
