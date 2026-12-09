using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Commands.CreatePayment;
using Studio.Application.Features.Transactions.Events;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Finance;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Cheques.Commands.CreateChequeBatch;

public class ChequeItemModel
{
    public string CheckNumber { get; set; }
    public string DueDate { get; set; }
    public string BankName { get; set; }
    public string BranchName { get; set; }
    public string OwnerName { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; }
}

/// <summary>
/// Payment modal → "cheque" pay type (<c>studio-cheque-v3.js</c>). Registers the cheques as <b>Pending</b> and, in the same
/// transaction, records each cheque's customer payment with <see cref="PaymentBuilder"/> (exactly like <c>Pay/Create</c>):
/// it shows in the customer's payments immediately and reduces the debt. Clearing later only changes the status; a bounced
/// or returned cheque reverses the payment once. One payment SMS is sent for the whole batch, after the commit.
/// Resubmitting the same <see cref="IdempotencyKey"/> returns the first batch instead of registering it twice.
/// </summary>
public class CreateChequeBatchCommand : IRequest<Result<ChequeBatchDto>>
{
    public long? FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public long? InvoiceId { get; set; }
    public long? ScheduleId { get; set; }
    public long? CashBankId { get; set; }
    public long? PayTypeId { get; set; }
    /// <summary>Sum the modal showed; must equal the sum of <see cref="Checks"/>.</summary>
    public decimal Price { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public string Desc { get; set; }
    public string TrackingCode { get; set; }
    public ShortUrlPaymentTypes? ShortUrlPaymentType { get; set; }
    public string IdempotencyKey { get; set; }
    public List<ChequeItemModel> Checks { get; set; } = new();
    /// <summary>Finance V3 «بابت» (same rule as Pay/Create, applied to the batch total). <c>null</c> = server default.</summary>
    public Studio.Application.Features.Finance.Ledger.PaymentAllocationRequest Allocation { get; set; }
}

public class ChequeBatchDto
{
    public Guid BatchId { get; set; }
    public List<long> ChequeIds { get; set; } = new();
    public decimal Total { get; set; }
    /// <summary>True when this was a resubmit of an already registered batch.</summary>
    public bool AlreadyRegistered { get; set; }
}

public class CreateChequeBatchCommandValidator : AbstractValidator<CreateChequeBatchCommand>
{
    public CreateChequeBatchCommandValidator()
    {
        RuleFor(x => x.Checks)
            .NotEmpty().WithMessage("حداقل یک چک وارد کنید")
            .Must(c => c == null || c.Count <= ChequeRules.MaxChequesPerBatch)
            .WithMessage($"حداکثر {ChequeRules.MaxChequesPerBatch} چک در هر ثبت مجاز است");
        RuleFor(x => x.Date).NotEmpty().WithMessage("تاریخ دریافت چک الزامی است");
        RuleFor(x => x.Time)
            .NotEmpty().WithMessage("ساعت دریافت چک الزامی است")
            .Must(t => t == null || TimeOnly.TryParse(t, out _)).WithMessage("ساعت دریافت چک معتبر نیست");
        RuleFor(x => x.CashBankId).NotNull().WithMessage("صندوق یا حساب مقصد را مشخص کنید");
        RuleFor(x => x.PayTypeId).NotNull().WithMessage("نوع پرداخت را انتخاب کنید");
        RuleFor(x => x)
            .Must(x => x.FamilyId.HasValue || x.ProjectId.HasValue || x.InvoiceId.HasValue || x.ScheduleId.HasValue)
            .WithMessage("این چک باید به مشتری، نوبت، فاکتور یا پروژه مربوط باشد");
        RuleFor(x => x.IdempotencyKey).MaximumLength(64);
        RuleFor(x => x.Desc).MaximumLength(1000);
        RuleFor(x => x.TrackingCode).MaximumLength(59);
        RuleFor(x => x)
            .Must(x => x.Checks == null || x.Checks.Count == 0 || x.Checks.Sum(c => c.Amount) == x.Price)
            .WithMessage("جمع مبالغ چک‌ها با مبلغ پرداخت برابر نیست");

        RuleForEach(x => x.Checks).ChildRules(c =>
        {
            c.RuleFor(i => i.Amount)
                .GreaterThan(0).WithMessage("مبلغ چک باید بزرگ‌تر از صفر باشد")
                .LessThanOrEqualTo(ChequeRules.MaxAmount).WithMessage("مبلغ چک بیش از حد مجاز است")
                .Must(a => a == decimal.Truncate(a)).WithMessage("مبلغ چک باید عدد صحیح باشد");
            c.RuleFor(i => i.CheckNumber).NotEmpty().WithMessage("شماره چک الزامی است").MaximumLength(30);
            c.RuleFor(i => i.BankName).NotEmpty().WithMessage("بانک صادرکننده الزامی است").MaximumLength(100);
            c.RuleFor(i => i.OwnerName).NotEmpty().WithMessage("صاحب چک الزامی است").MaximumLength(200);
            c.RuleFor(i => i.BranchName).MaximumLength(100);
            c.RuleFor(i => i.Description).MaximumLength(1000);
            c.RuleFor(i => i.DueDate)
                .Must(d => ChequeRules.NormalizeDate(d) != null).WithMessage("تاریخ سررسید چک معتبر نیست");
        });
    }
}

public class CreateChequeBatchCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService,
    ICurrentUserService currentUserService,
    IDomainEventDispatcher domainEventDispatcher,
    IScheduleNotifications appointmentNotifications)
    : IRequestHandler<CreateChequeBatchCommand, Result<ChequeBatchDto>>
{
    public async Task<Result<ChequeBatchDto>> Handle(CreateChequeBatchCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var receivedDate = ChequeRules.NormalizeDate(request.Date);
        if (receivedDate == null)
            return Result<ChequeBatchDto>.Invalid("تاریخ دریافت چک معتبر نیست");
        var receivedTime = TimeOnly.Parse(request.Time).ToString("HH:mm");

        // Resolve the customer from the context, the same way Pay/Create does (tenant query filters apply).
        var familyId = request.FamilyId;
        if (!familyId.HasValue && request.ProjectId.HasValue)
            familyId = await uow.Projects.Where(x => x.Id == request.ProjectId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
        if (!familyId.HasValue && request.InvoiceId.HasValue)
            familyId = await uow.Invoices.Where(x => x.Id == request.InvoiceId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
        if (!familyId.HasValue && request.ScheduleId.HasValue)
            familyId = await uow.Schedules.Where(x => x.Id == request.ScheduleId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
        if (!familyId.HasValue || !await uow.Families.AnyAsync(x => x.Id == familyId, ct))
            return Result<ChequeBatchDto>.NotFound("مشتری این چک یافت نشد");

        var key = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : request.IdempotencyKey.Trim();
        ChequeBatchDto batch = null;
        List<Transaction> payments = [];

        var operationId = Guid.NewGuid();
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantId), tct);
            if (key != null)
            {
                // Serialize resubmits of one key; a retry after a lost response gets the original batch back.
                await uow.AcquireExclusiveLockAsync($"cheque-batch:{tenantId}:{key}", tct);
                var existing = await uow.Cheques
                    .IgnoreQueryFilters()
                    .Where(x => x.TenantId == tenantId && x.IdempotencyKey == key)
                    .Select(x => new { x.Id, x.BatchId, x.Amount })
                    .ToListAsync(tct);
                if (existing.Count > 0)
                {
                    batch = new ChequeBatchDto
                    {
                        BatchId = existing[0].BatchId,
                        ChequeIds = existing.Select(x => x.Id).ToList(),
                        Total = existing.Sum(x => x.Amount),
                        AlreadyRegistered = true
                    };
                    return Result.Ok();
                }
            }

            long[] scheduleIds = request.ScheduleId is > 0 ? [request.ScheduleId.Value] : [];
            var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, tct);
            var batchId = Guid.NewGuid();
            var cheques = request.Checks.Select(c =>
            {
                var cheque = new Cheque
                {
                    TenantId = tenantId,
                    FamilyId = familyId.Value,
                    ProjectId = request.ProjectId,
                    InvoiceId = request.InvoiceId,
                    ScheduleId = request.ScheduleId,
                    Amount = c.Amount,
                    CheckNumber = c.CheckNumber.Trim(),
                    BankName = c.BankName.Trim(),
                    BranchName = c.BranchName?.Trim(),
                    OwnerName = c.OwnerName.Trim(),
                    DueDate = ChequeRules.NormalizeDate(c.DueDate),
                    Description = string.IsNullOrWhiteSpace(c.Description) ? request.Desc?.Trim() : c.Description.Trim(),
                    ReceivedDate = receivedDate,
                    ReceivedTime = receivedTime,
                    PayTypeId = request.PayTypeId,
                    CashBankId = request.CashBankId,
                    TrackingCode = request.TrackingCode?.Trim(),
                    PaymentPurpose = request.ShortUrlPaymentType ?? ShortUrlPaymentTypes.ProjectDebit,
                    BatchId = batchId,
                    IdempotencyKey = key
                };
                cheque.History.Add(ChequeRules.History(cheque, ChequeHistoryActions.Create, null,
                    [new ChequeChangeDto { Field = "status", OldValue = null, NewValue = nameof(ChequeStatuses.Pending) }]));
                return cheque;
            }).ToList();

            // The money is received now: one payment per cheque, built exactly like Pay/Create. Any failure rolls the batch back.
            FinanceSession session = null;
            foreach (var cheque in cheques)
            {
                var built = await PaymentBuilder.BuildAsync(uow, currentUserService, tenantService,
                    ChequePayments.BuildPaymentRequest(cheque, receivedDate, receivedTime, ChequePayments.ReceiptDescription(cheque, request.Desc)), tct);
                if (!built.Success)
                    return built;

                // Finance V3: the excess rule is checked once on the batch total, then each cheque's payment is split in
                // order (the in-memory ledger carries what the previous cheques already paid).
                if (session == null)
                {
                    session = await FinanceSession.OpenAsync(uow, tenantId, familyId.Value, tct);
                    var check = session.ValidateReceipt(request.Checks.Sum(c => c.Amount), built.Data.PayRegard,
                        built.Data.ProjectId, built.Data.InvoiceId, request.Allocation);
                    if (!check.Success)
                        return check;
                }
                var allocated = session.AllocateReceipt(built.Data, request.Allocation, strict: false);
                if (!allocated.Success)
                    return allocated;

                cheque.TryRecordPayment(built.Data);
                payments.Add(built.Data);
            }

            uow.Cheques.AddRange(cheques);
            var result = await uow.SaveChangesAsync(tct);
            if (result.Success)
            {
                batch = new ChequeBatchDto
                {
                    BatchId = batchId,
                    ChequeIds = cheques.Select(x => x.Id).ToList(),
                    Total = cheques.Sum(x => x.Amount)
                };
            }
            if (!result.Success)
                return result;
            var after = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, tct);
            await appointmentNotifications.StageAsync(before, after, operationId, tct);
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (!saved.Success)
        {
            foreach (var payment in payments)
                payment.ClearDomainEvents();
            return saved.Failed<ChequeBatchDto>();
        }

        await DispatchOneSmsAsync(payments, ct); // after commit only

        var ok = Result<ChequeBatchDto>.Ok(batch);
        ok.Message = batch.AlreadyRegistered
            ? "این چک‌ها قبلاً ثبت شده‌اند"
            : "چک‌ها در وضعیت «در انتظار وصول» ثبت شدند و پرداخت مشتری ثبت گردید";
        return ok;
    }

    /// <summary>One batch = one SMS: the first payment's event carries the batch total, the others are dropped.</summary>
    private async Task DispatchOneSmsAsync(List<Transaction> payments, CancellationToken ct)
    {
        if (payments.Count == 0)
            return;
        var total = payments.Sum(x => x.BesPrice);
        foreach (var payment in payments.Skip(1))
            payment.ClearDomainEvents();
        var first = payments[0];
        foreach (var e in first.DomainEvents.OfType<CreateTransactionEvent>())
            e.Price = total.ToFinanPrice();
        await domainEventDispatcher.DispatchEventsAsync(first.DomainEvents, ct);
        first.ClearDomainEvents();
    }
}
