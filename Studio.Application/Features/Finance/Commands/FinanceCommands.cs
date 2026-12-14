using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Finance.Commands;

// Finance V3 commands (contract §2). Permissions: ApplyCredit = core staff (moves money already received between the
// customer's own debts); RefundCredit and Void = Admin only (money leaves / a receipt is cancelled), enforced here as a
// Forbidden envelope like DeletePayment (SEC-F02). Every change is logged in FinancialAuditLog in the same transaction.

#region ApplyCredit

public class ApplyCreditCommand : IRequest<Result>
{
    public long? FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public long? InvoiceId { get; set; }
    public decimal Amount { get; set; }
}

public class ApplyCreditCommandValidator : AbstractValidator<ApplyCreditCommand>
{
    public ApplyCreditCommandValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("مبلغ باید بزرگ‌تر از صفر باشد")
            .Must(a => a == decimal.Truncate(a)).WithMessage("مبلغ باید عدد صحیح باشد");
        RuleFor(x => x).Must(x => x.ProjectId is > 0 || x.InvoiceId is > 0).WithMessage("پروژه یا فاکتور مقصد مشخص نیست");
    }
}

public class ApplyCreditCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService) : IRequestHandler<ApplyCreditCommand, Result>
{
    public async Task<Result> Handle(ApplyCreditCommand request, CancellationToken ct)
    {
        var target = await FinanceTargets.ResolveAsync(uow, request.FamilyId, request.ProjectId, request.InvoiceId, ct);
        if (!target.Success)
            return target;
        var (familyId, projectId, invoiceId) = target.Data;
        var tenantId = tenantService.CurrentTenant.TenantId;

        decimal applied = 0;
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            var session = await FinanceSession.OpenAsync(uow, tenantId, familyId, tct);
            var done = await session.ApplyCreditAsync(request.Amount, invoiceId == null ? projectId : null, invoiceId, tct);
            if (!done.Success)
                return (Result)done;
            applied = done.Data;
            return await uow.SaveChangesAsync(tct);
        }, ct);
        return result.Success ? Result.Ok($"{applied.ToFinanPrice()} از اعتبار آزاد مشتری برای این بدهی استفاده شد") : result;
    }
}

#endregion

#region RefundCredit

public class RefundCreditCommand : IRequest<Result<long>>
{
    public long FamilyId { get; set; }
    public decimal Amount { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public long? CashBankId { get; set; }
    public string Reason { get; set; }
}

public class RefundCreditCommandValidator : AbstractValidator<RefundCreditCommand>
{
    public RefundCreditCommandValidator()
    {
        RuleFor(x => x.FamilyId).GreaterThan(0).WithMessage("مشتری مشخص نیست");
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("مبلغ برگشتی باید بزرگ‌تر از صفر باشد")
            .Must(a => a == decimal.Truncate(a)).WithMessage("مبلغ باید عدد صحیح باشد");
        RuleFor(x => x.Date).NotEmpty().WithMessage("تاریخ را مشخص کنید");
        RuleFor(x => x.Time).NotEmpty().WithMessage("ساعت را مشخص کنید")
            .Must(t => t == null || TimeOnly.TryParse(t.ToEnglishNumber(), out _)).WithMessage("ساعت معتبر نیست");
        RuleFor(x => x.CashBankId).NotNull().GreaterThan(0).WithMessage("صندوق / بانک مبدأ را مشخص کنید");
        RuleFor(x => x.Reason).NotEmpty().WithMessage("دلیل برگشت وجه الزامی است").MaximumLength(450);
    }
}

public class RefundCreditCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser)
    : IRequestHandler<RefundCreditCommand, Result<long>>
{
    public async Task<Result<long>> Handle(RefundCreditCommand request, CancellationToken ct)
    {
        if (currentUser.Role != Domain.Enums.Roles.Admin)
            return Result<long>.Forbidden("برگشت وجه به مشتری فقط توسط مدیر سیستم امکان‌پذیر است");

        var date = new PersianDate(request.Date.ToEnglishNumber());
        if (!date.IsValidDate)
            return Result<long>.Invalid("تاریخ وارد شده معتبر نمی باشد");
        var time = TimeOnly.Parse(request.Time.ToEnglishNumber());
        if (!await uow.Families.AnyAsync(x => x.Id == request.FamilyId, ct))
            return Result<long>.NotFound("مشتری یافت نشد");
        if (!await uow.Items.AnyAsync(x => x.Id == request.CashBankId, ct))
            return Result<long>.Invalid("صندوق / بانک انتخاب‌شده معتبر نیست");

        var tenantId = tenantService.CurrentTenant.TenantId;
        var isToman = await uow.Settings.Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
            .Select(x => x.Value).SingleOrDefaultAsync(ct) == "1";

        Transaction refund = null;
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            var session = await FinanceSession.OpenAsync(uow, tenantId, request.FamilyId, tct);
            var done = session.Refund(request.Amount, date.Date, date.MiladiDate.Value.Date + time.ToTimeSpan(),
                request.CashBankId.Value, request.Reason.Trim(), isToman ? "IRT" : "IRR");
            if (!done.Success)
                return (Result)done;
            refund = done.Data;
            return await uow.SaveChangesAsync(tct);
        }, ct);
        if (!result.Success)
            return result.Failed<long>();
        var ok = Result<long>.Ok(refund.Id);
        ok.Message = "برگشت وجه به مشتری ثبت شد";
        return ok;
    }
}

#endregion

#region Void

/// <summary><c>POST /Pay/Void</c>: void instead of delete. The row stays; a counter-entry cancels it; balances are recalculated.</summary>
public class VoidPaymentCommand : IRequest<Result>
{
    public long Id { get; set; }
    public string Reason { get; set; }
}

public class VoidPaymentCommandValidator : AbstractValidator<VoidPaymentCommand>
{
    public VoidPaymentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().WithMessage("دلیل ابطال الزامی است").MaximumLength(450);
    }
}

public class VoidPaymentCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser,
    IScheduleNotifications appointmentNotifications) : IRequestHandler<VoidPaymentCommand, Result>
{
    public async Task<Result> Handle(VoidPaymentCommand request, CancellationToken ct)
    {
        if (currentUser.Role != Domain.Enums.Roles.Admin)
            return Result.Forbidden("ابطال پرداخت فقط توسط مدیر سیستم امکان‌پذیر است");

        var tenantId = tenantService.CurrentTenant.TenantId;
        var operationId = Guid.NewGuid();
        var reason = request.Reason.Trim();
        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            // Same order as DeletePayment: the tenant's schedule-notification lock first (a voided deposit can cancel a booking).
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantId), tct);
            var pay = await uow.Transactions.SingleOrDefaultAsync(x => x.Id == request.Id, tct);
            if (pay == null)
                return Result.NotFound("پرداخت یافت نشد");

            var rule = VoidRules.Check(pay.PayRegard, pay.IsVoided, pay.VoidOfTransactionId != null, pay.OnlinePaymentId != null,
                pay.BedPrice, pay.BesPrice);
            if (!rule.Success)
                return rule;
            if (await uow.Cheques.IgnoreQueryFilters().AnyAsync(x => x.TenantId == pay.TenantId
                    && (x.PaymentTransactionId == pay.Id || x.ReversalTransactionId == pay.Id), tct))
                return Result.Conflict("این پرداخت مربوط به یک چک است؛ برگشت یا حذف آن را از صفحه مدیریت چک‌ها انجام دهید");

            long[] scheduleIds = pay.ScheduleId is > 0 ? [pay.ScheduleId.Value] : [];
            var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, tct);

            var session = await FinanceSession.OpenAsync(uow, tenantId, pay.FamilyId, tct);
            if (pay.PayRegard == PayRegards.CreditRefund)
            {
                await session.ReleaseRefundAsync(pay.Id, tct);
            }
            else
            {
                var released = await session.ReleasePaymentAsync(pay.Id, allowRefunded: false, tct);
                if (!released.Success)
                    return released;
            }

            var now = DateTime.Now;
            var counter = pay.BuildVoid(reason, currentUser.UserId, now, now.ToShamsi(),
                $"ابطال {pay.PayRegard.ToPersian()} - {reason}");
            uow.Transactions.Add(counter);
            session.Audit(FinancialAuditActions.VoidPayment, pay.BesPrice != 0 ? pay.BesPrice : pay.BedPrice,
                pay.ProjectId, pay.InvoiceId, pay.Id, reason);

            var saved = await uow.SaveChangesAsync(tct);
            if (!saved.Success)
                return saved;
            var after = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, tct);
            await appointmentNotifications.StageAsync(before, after, operationId, tct);
            saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result.Ok("پرداخت باطل شد") : saved;
        }, ct);
    }
}

/// <summary>Pure rules for <see cref="VoidPaymentCommandHandler"/>.</summary>
public static class VoidRules
{
    public static Result Check(PayRegards payRegard, bool isVoided, bool isCounterEntry, bool isOnlinePayment, decimal bed, decimal bes)
    {
        if (isVoided || isCounterEntry)
            return Result.Conflict("این پرداخت قبلاً باطل شده است");
        if (payRegard is PayRegards.InvoicePrice or PayRegards.InvoiceDiscount)
            return Result.Conflict("این ردیف مربوط به فاکتور است و فقط از طریق ویرایش یا حذف فاکتور تغییر می‌کند");
        if (isOnlinePayment)
            return Result.Conflict("پرداخت آنلاین تأییدشده توسط درگاه قابل ابطال نیست؛ برای پس دادن مبلغ از «برگشت اعتبار به مشتری» استفاده کنید");
        if (payRegard == PayRegards.CreditRefund ? bed <= 0 : bes <= 0)
            return Result.Conflict("این ردیف قابل ابطال نیست");
        return Result.Ok();
    }
}

#endregion

/// <summary>Resolves and checks (same customer) the family / project / invoice of a finance command.</summary>
public static class FinanceTargets
{
    public static async Task<Result<(long FamilyId, long? ProjectId, long? InvoiceId)>> ResolveAsync(IStudioUnitOfWork uow,
        long? familyId, long? projectId, long? invoiceId, CancellationToken ct)
    {
        familyId = familyId is > 0 ? familyId : null;
        projectId = projectId is > 0 ? projectId : null;
        invoiceId = invoiceId is > 0 ? invoiceId : null;
        if (invoiceId != null)
        {
            var inv = await uow.Invoices.AsNoTracking().Where(x => x.Id == invoiceId).Select(x => new { x.FamilyId, x.ProjectId }).SingleOrDefaultAsync(ct);
            if (inv == null)
                return Result<(long, long?, long?)>.NotFound("فاکتور یافت نشد");
            if ((familyId ?? inv.FamilyId) != inv.FamilyId || (projectId != null && inv.ProjectId != projectId))
                return Result<(long, long?, long?)>.Invalid("فاکتور متعلق به این مشتری/پروژه نیست");
            familyId = inv.FamilyId;
            projectId ??= inv.ProjectId;
        }
        if (projectId != null)
        {
            var pf = await uow.Projects.AsNoTracking().Where(x => x.Id == projectId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
            if (pf == null)
                return Result<(long, long?, long?)>.NotFound("پروژه یافت نشد");
            if ((familyId ?? pf) != pf)
                return Result<(long, long?, long?)>.Invalid("پروژه متعلق به این مشتری نیست");
            familyId = pf;
        }
        if (familyId == null || !await uow.Families.AnyAsync(x => x.Id == familyId, ct))
            return Result<(long, long?, long?)>.NotFound("مشتری یافت نشد");
        return Result<(long, long?, long?)>.Ok((familyId.Value, projectId, invoiceId));
    }
}
