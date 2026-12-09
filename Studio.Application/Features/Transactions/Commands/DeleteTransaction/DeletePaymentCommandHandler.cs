using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Finance;

namespace Studio.Application.Features.Transactions.Commands.DeletePayment;

/// <summary>
/// Deletes a manual ledger entry (SEC-F02). Rules:
/// <list type="bullet">
/// <item>Admin only — financial records are not deleted by other roles. Enforced here (a <c>Result.Forbidden</c>
/// envelope the pages display) rather than by an API attribute, whose bare 403 would log the user out.</item>
/// <item>Invoice price / discount rows belong to their invoice and change only through it.</item>
/// <item>Gateway-verified online payments cannot be deleted by anyone: the money was received; correct it with a
/// counter-entry.</item>
/// <item>The delete is a soft delete stamped with who and when (<c>SoftDeleteInterceptor</c>) — the row, amount and
/// family stay in the table as the audit trail.</item>
/// </list>
/// </summary>
public class DeletePaymentCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService,
    ICurrentTenantService tenantService, IScheduleNotifications appointmentNotifications)
    : IRequestHandler<DeletePaymentCommand, Result>
{
    public async Task<Result> Handle(DeletePaymentCommand request, CancellationToken cancellationToken)
    {
        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), ct);
            var pay = await uow.Transactions.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
            if (pay == null)
                return Result.NotFound("پرداخت یافت نشد");

            var rule = PaymentDeletionRules.Check(currentUserService.Role == Domain.Enums.Roles.Admin, pay.PayRegard, pay.OnlinePaymentId != null);
            if (!rule.Success)
                return rule;

            // A cheque's payment and reversal are ledger history; correct them through the cheque lifecycle.
            if (await uow.Cheques.IgnoreQueryFilters().AnyAsync(x => x.TenantId == pay.TenantId && (x.PaymentTransactionId == pay.Id || x.ReversalTransactionId == pay.Id), ct))
                return Result.Conflict("این پرداخت مربوط به یک چک است و قابل حذف نیست؛ وضعیت یا حذف چک را از صفحه مدیریت چک‌ها انجام دهید");

            // Finance V3: a voided row and its counter-entry are history; a deleted payment no longer pays its invoices.
            if (pay.IsVoided || pay.VoidOfTransactionId != null)
                return Result.Conflict("این ردیف باطل شده و قابل حذف نیست");
            var session = await FinanceSession.OpenAsync(uow, tenantService.CurrentTenant.TenantId, pay.FamilyId, ct);
            if (pay.PayRegard == PayRegards.CreditRefund)
            {
                await session.ReleaseRefundAsync(pay.Id, ct);
            }
            else
            {
                var released = await session.ReleasePaymentAsync(pay.Id, allowRefunded: false, ct);
                if (!released.Success)
                    return released;
            }

            long[] scheduleIds = pay.ScheduleId is > 0 ? [pay.ScheduleId.Value] : [];
            var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, ct);
            uow.Transactions.Remove(pay);
            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                return saved;
            var after = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, ct);
            await appointmentNotifications.StageAsync(before, after, operationId, ct);
            return await uow.SaveChangesAsync(ct);
        }, cancellationToken);
    }
}

/// <summary>Pure rules for <see cref="DeletePaymentCommandHandler"/> (SEC-F02).</summary>
public static class PaymentDeletionRules
{
    public static Result Check(bool actorIsAdmin, PayRegards payRegard, bool isOnlinePayment)
    {
        if (!actorIsAdmin)
            return Result.Forbidden("حذف پرداخت فقط توسط مدیر سیستم امکان‌پذیر است");
        if (payRegard is PayRegards.InvoicePrice or PayRegards.InvoiceDiscount)
            return Result.Conflict("این ردیف مربوط به فاکتور است و فقط از طریق ویرایش یا حذف فاکتور تغییر می‌کند");
        if (isOnlinePayment)
            return Result.Conflict("پرداخت آنلاین تأییدشده توسط درگاه قابل حذف نیست؛ برای اصلاح، ردیف اصلاحی ثبت کنید");
        return Result.Ok();
    }
}
