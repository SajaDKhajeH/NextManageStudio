using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Commands.CreatePayment;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Enums;
using Studio.Application.Features.Schedules.Notifications;

namespace Studio.Application.Features.Cheques.Commands.ChangeChequeStatus;

/// <summary>
/// Moves a cheque through its lifecycle (<see cref="Cheque.AllowedNext"/>). The payment already exists since the cheque was
/// received (<c>CreateChequeBatch</c>), so <b>Cleared</b> only changes the status. <b>Bounced / Returned</b> reverse that payment
/// once (<see cref="ChequePayments.ReversePaymentAsync"/>) in the same save; re-presenting a bounced cheque (→ Pending)
/// records a fresh payment (no SMS). Cleared and Returned are final.
/// </summary>
public class ChangeChequeStatusCommand : IRequest<Result>
{
    public long ChequeId { get; set; }
    public int? ExpectedVersion { get; set; }
    public string NewStatus { get; set; }
    public string Note { get; set; }
    /// <summary>Required when <see cref="NewStatus"/> is Cleared.</summary>
    public string ClearedDate { get; set; }
    /// <summary>Obsolete: the payment's account is fixed when the cheque is received; clearing ignores this value (kept so older clients still bind).</summary>
    public long? CashBankId { get; set; }
}

public class ChangeChequeStatusCommandValidator : AbstractValidator<ChangeChequeStatusCommand>
{
    public ChangeChequeStatusCommandValidator()
    {
        RuleFor(x => x.ChequeId).GreaterThan(0);
        RuleFor(x => x.ExpectedVersion).NotNull().WithMessage("نسخه چک مشخص نیست؛ فهرست را بارگذاری مجدد کنید");
        RuleFor(x => x.NewStatus)
            .Must(s => ChequeRules.TryParseStatus(s, out _)).WithMessage("وضعیت جدید معتبر نیست");
        RuleFor(x => x.Note).NotEmpty().WithMessage("دلیل تغییر وضعیت الزامی است").MaximumLength(1000);
        When(x => x.NewStatus == nameof(ChequeStatuses.Cleared), () =>
        {
            RuleFor(x => x.ClearedDate)
                .Must(d => ChequeRules.NormalizeDate(d) != null).WithMessage("تاریخ وصول معتبر نیست");
        });
    }
}

public class ChangeChequeStatusCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService,
    ICurrentUserService currentUserService,
    IScheduleNotifications appointmentNotifications)
    : IRequestHandler<ChangeChequeStatusCommand, Result>
{
    public async Task<Result> Handle(ChangeChequeStatusCommand request, CancellationToken ct)
    {
        ChequeRules.TryParseStatus(request.NewStatus, out var next);

        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync(txCt => ChangeAsync(request, next, operationId, txCt), ct);
    }

    private async Task<Result> ChangeAsync(ChangeChequeStatusCommand request, ChequeStatuses next, Guid operationId, CancellationToken txCt)
    {
        await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);
        var scheduleIds = await uow.Cheques.Where(x => x.Id == request.ChequeId && x.ScheduleId != null)
            .Select(x => x.ScheduleId.Value).ToArrayAsync(txCt);
        var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, txCt);
        var result = await ChequeWrite.RunAsync(uow, tenantService.CurrentTenant.TenantId, request.ChequeId, request.ExpectedVersion,
            async (cheque, tct) =>
            {
                var before = ChequeRules.Snapshot(cheque);
                var previous = cheque.Status;

                if (next == previous)
                    return Result.Invalid("وضعیت جدید با وضعیت فعلی یکسان است");
                if (!Cheque.AllowedNext(previous).Contains(next))
                    return Result.Invalid(previous is ChequeStatuses.Cleared or ChequeStatuses.Returned
                        ? "وضعیت این چک نهایی است و قابل تغییر نیست"
                        : "این تغییر وضعیت مجاز نیست");

                var changes = new List<ChequeChangeDto>();
                if (next == ChequeStatuses.Cleared)
                {
                    // Status only: the customer's payment was recorded when the cheque was received.
                    var clearedDate = ChequeRules.NormalizeDate(request.ClearedDate);
                    if (!cheque.TryClear(clearedDate))
                        return Result.Conflict("پرداخت فعالی برای این چک ثبت نشده است؛ وصول ممکن نیست");
                }
                else if (next == ChequeStatuses.Pending)
                {
                    // Re-presented after a bounce: the money counts again, so record a fresh payment (once).
                    var built = await PaymentBuilder.BuildAsync(uow, currentUserService, tenantService,
                        ChequePayments.BuildPaymentRequest(cheque, ChequeRules.Today(), DateTime.Now.ToString("HH:mm"),
                            ChequePayments.ReceiptDescription(cheque, "ارائه مجدد")), tct);
                    if (!built.Success)
                        return built;
                    built.Data.ClearDomainEvents(); // the customer was already told about this cheque
                    if (!cheque.TryRecordPayment(built.Data))
                        return Result.Conflict("پرداخت این چک قبلاً ثبت شده است");
                    // Finance V3: the fresh payment is split again (server default: cheque's invoice → project → oldest debts).
                    var session = await Finance.FinanceSession.OpenAsync(uow, cheque.TenantId, built.Data.FamilyId, tct);
                    var allocated = session.AllocateReceipt(built.Data, null, strict: false);
                    if (!allocated.Success)
                        return allocated;
                    cheque.TryChangeStatus(next);
                    changes.Add(new ChequeChangeDto { Field = "payment", OldValue = null, NewValue = "ثبت شد" });
                }
                else
                {
                    // Bounced / Returned: cancel the payment exactly once (a no-op when it was already reversed by the bounce).
                    var reversed = await ChequePayments.ReversePaymentAsync(uow, cheque, request.Note, tct);
                    if (!reversed.Success)
                        return reversed;
                    cheque.TryChangeStatus(next);
                    if (reversed.Data != null)
                        changes.Add(new ChequeChangeDto { Field = "payment", OldValue = null, NewValue = "برگشت داده شد" });
                }

                changes.InsertRange(0, ChequeRules.Diff(before, ChequeRules.Snapshot(cheque)));
                if (next == ChequeStatuses.Cleared)
                    changes.Add(new ChequeChangeDto { Field = "clearedDate", OldValue = null, NewValue = cheque.ClearedDate });
                uow.ChequeHistories.Add(ChequeRules.History(cheque, ChequeHistoryActions.StatusChange, request.Note, changes));
                return Result.Ok(next switch
                {
                    ChequeStatuses.Cleared => "چک وصول شد",
                    ChequeStatuses.Pending => "چک مجدداً در انتظار وصول قرار گرفت و پرداخت آن ثبت شد",
                    _ => "وضعیت چک تغییر کرد و پرداخت مشتری برگشت داده شد"
                });
            }, txCt);

        if (!result.Success)
            return result;
        var after = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, txCt);
        await appointmentNotifications.StageAsync(before, after, operationId, txCt);
        var saved = await uow.SaveChangesAsync(txCt);
        return saved.Success ? result : saved;
    }
}
