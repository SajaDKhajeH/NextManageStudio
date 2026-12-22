using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Application.Features.Schedules.Notifications;

namespace Studio.Application.Features.Cheques.Commands.DeleteCheque;

/// <summary>Soft-deletes a cheque registered by mistake and, in the same save, reverses its payment (once) so the debt is restored. A cleared cheque cannot be deleted.</summary>
public class DeleteChequeCommand : IRequest<Result>
{
    public long ChequeId { get; set; }
    public int? ExpectedVersion { get; set; }
    public string Reason { get; set; }
}

public class DeleteChequeCommandValidator : AbstractValidator<DeleteChequeCommand>
{
    public DeleteChequeCommandValidator()
    {
        RuleFor(x => x.ChequeId).GreaterThan(0);
        RuleFor(x => x.ExpectedVersion).NotNull().WithMessage("نسخه چک مشخص نیست؛ فهرست را بارگذاری مجدد کنید");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("دلیل حذف چک الزامی است").MaximumLength(1000);
    }
}

public class DeleteChequeCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService,
    IScheduleNotifications appointmentNotifications, ICurrentUserService currentUser)
    : IRequestHandler<DeleteChequeCommand, Result>
{
    public async Task<Result> Handle(DeleteChequeCommand request, CancellationToken ct)
    {
        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync(txCt => DeleteAsync(request, operationId, txCt), ct);
    }

    private async Task<Result> DeleteAsync(DeleteChequeCommand request, Guid operationId, CancellationToken txCt)
    {
        await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);
        var scheduleIds = await uow.Cheques.Where(x => x.Id == request.ChequeId && x.ScheduleId != null)
            .Select(x => x.ScheduleId.Value).ToArrayAsync(txCt);
        var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, txCt);
        var result = await ChequeWrite.RunAsync(uow, tenantService.CurrentTenant.TenantId, request.ChequeId, request.ExpectedVersion, async (cheque, tct) =>
        {
            if (!cheque.IsDeletable)
                return Result.Invalid("چک وصول‌شده قابل حذف نیست؛ برای برگشت مبلغ از سند مالی استفاده کنید");

            // A pending cheque already reduced the debt; deleting it must cancel that payment (no-op when already reversed).
            var reversed = await ChequePayments.ReversePaymentAsync(uow, cheque, request.Reason, tct);
            if (!reversed.Success)
                return reversed;

            cheque.Touch();
            var changes = new List<ChequeChangeDto> { new() { Field = "deleted", OldValue = "false", NewValue = "true" } };
            if (reversed.Data != null)
                changes.Add(new ChequeChangeDto { Field = "payment", OldValue = null, NewValue = "برگشت داده شد" });
            uow.ChequeHistories.Add(ChequeRules.History(cheque, ChequeHistoryActions.Delete, request.Reason, changes));
            // Soft delete by hand, not Cheques.Remove: Remove makes EF sever the history row added above (required FK,
            // Restrict) and throw before the soft-delete interceptor runs. History and both ledger rows stay.
            cheque.Deleted = true;
            cheque.DeletedTime = DateTime.Now;
            if (currentUser.UserId > 0)
                cheque.DeletedById = currentUser.UserId;
            return Result.Ok("چک حذف شد");
        }, txCt);
        if (!result.Success)
            return result;
        var after = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, txCt);
        await appointmentNotifications.StageAsync(before, after, operationId, txCt);
        var saved = await uow.SaveChangesAsync(txCt);
        return saved.Success ? result : saved;
    }
}
