using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Application.Features.Transactions.Commands.DeletePayment;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

public class DeleteScheduleCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService,
    ICurrentUserService currentUserService, IScheduleNotifications appointmentNotifications) : IRequestHandler<DeleteScheduleCommand, Result<DeleteCommandDto>>
{
    public async Task<Result<DeleteCommandDto>> Handle(DeleteScheduleCommand request, CancellationToken ct)
    {
        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);
            var schedule = await uow.Schedules.FirstOrDefaultAsync(x => x.Id == request.Id, txCt);
            if (schedule == null)
                return Result<DeleteCommandDto>.Failed("Schedule not found.");

            var deposits = await uow.Transactions
                .Where(x => x.ScheduleId == request.Id && x.PayRegard == PayRegards.ScheduleDeposit)
                .ToListAsync(txCt);
            if (deposits.Count > 0)
            {
                if (request.DeleteDeposit == null)
                    return Result<DeleteCommandDto>.Ok(new DeleteCommandDto(true, deposits.Sum(x => x.BesPrice)));

                if (request.DeleteDeposit == true)
                {
                    // Same rules as deleting a payment by hand: admin only, no gateway-verified or cheque-linked rows.
                    var isAdmin = currentUserService.Role == Domain.Enums.Roles.Admin;
                    foreach (var deposit in deposits)
                    {
                        var rule = PaymentDeletionRules.Check(isAdmin, deposit.PayRegard, deposit.OnlinePaymentId != null);
                        if (!rule.Success)
                            return rule.Failed<DeleteCommandDto>();
                        if (await uow.Cheques.IgnoreQueryFilters().AnyAsync(x => x.TenantId == deposit.TenantId
                                && (x.PaymentTransactionId == deposit.Id || x.ReversalTransactionId == deposit.Id), txCt))
                            return Result<DeleteCommandDto>.Conflict("پیش‌پرداخت این نوبت مربوط به یک چک است و قابل حذف نیست؛ ابتدا از صفحه مدیریت چک‌ها اقدام کنید");
                    }
                }
            }

            var before = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            if (request.DeleteDeposit == true)
            {
                // Finance V3: a deleted deposit no longer pays anything (legacy deposits may have been allocated by the backfill).
                foreach (var familyDeposits in deposits.Where(d => !d.IsVoided).GroupBy(d => d.FamilyId))
                {
                    var session = await Finance.FinanceSession.OpenAsync(uow, tenantService.CurrentTenant.TenantId, familyDeposits.Key, txCt);
                    foreach (var deposit in familyDeposits)
                    {
                        var released = await session.ReleasePaymentAsync(deposit.Id, allowRefunded: false, txCt);
                        if (!released.Success)
                            return released.Failed<DeleteCommandDto>();
                    }
                }
                foreach (var deposit in deposits)
                    uow.Transactions.Remove(deposit);
            }
            uow.Schedules.Remove(schedule);

            var reminderNotifs = await uow.NotificationSchedules
                .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == request.Id
                    && x.TemplateKey == NotificationTemplateKeys.ScheduleReminder
                    && x.SentAt == null && !x.Canceled)
                .ToListAsync(txCt);
            foreach (var reminder in reminderNotifs)
            {
                reminder.Canceled = true;
                reminder.CanceledById = currentUserService.UserId;
                reminder.CanceledTime = DateTime.UtcNow;
            }

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved.Failed<DeleteCommandDto>();
            var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            await appointmentNotifications.StageAsync(before, after, operationId, txCt);
            saved = await uow.SaveChangesAsync(txCt);
            return saved.Success
                ? Result<DeleteCommandDto>.Ok(new DeleteCommandDto(IsConfirmationNeeded: false))
                : saved.Failed<DeleteCommandDto>();
        }, ct);
    }
}
