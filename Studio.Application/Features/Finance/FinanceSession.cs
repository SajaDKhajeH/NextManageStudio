using System.Text.Json;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Finance;

/// <summary>Per-customer application lock of Finance V3 (taken last, after any lock the command already holds).</summary>
public static class FinanceLock
{
    public static string For(int tenantId, long familyId) => $"finance:{tenantId}:{familyId}";
}

/// <summary>
/// Command side of Finance V3. Must run inside <c>IUnitOfWork.ExecuteInTransactionAsync</c>: <see cref="OpenAsync"/> takes
/// the customer's lock, then reads the committed ledger, so plans are made against data no other request is changing.
/// Methods add/modify tracked entities only; the caller saves once (one command = one save).
/// </summary>
public sealed class FinanceSession
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly IStudioUnitOfWork _uow;
    private readonly int _tenantId;
    private readonly long? _actorId;
    private readonly Dictionary<long, Transaction> _newPayments = new();

    public FamilyLedger Ledger { get; }
    public long FamilyId => Ledger.FamilyId;

    private FinanceSession(IStudioUnitOfWork uow, int tenantId, FamilyLedger ledger, long? actorId)
    {
        _uow = uow;
        _tenantId = tenantId;
        Ledger = ledger;
        _actorId = actorId;
    }

    /// <param name="actorId">Set explicitly for anonymous requests (gateway callback), where no user stamps creation info.</param>
    public static async Task<FinanceSession> OpenAsync(IStudioUnitOfWork uow, int tenantId, long familyId, CancellationToken ct, long? actorId = null)
    {
        await uow.AcquireExclusiveLockAsync(FinanceLock.For(tenantId, familyId), ct);
        var ledger = await FamilyLedgerReader.LoadAsync(uow, familyId, ct);
        return new FinanceSession(uow, tenantId, ledger, actorId);
    }

    private PaymentAllocation NewAllocation(PaymentAllocationKinds kind, decimal amount) => new()
    {
        TenantId = _tenantId,
        CreatedById = _actorId ?? 0,
        Amount = amount,
        Kind = kind
    };

    private Transaction PaymentEntity(long key)
        => _newPayments.TryGetValue(key, out var entity) ? entity : null;

    /// <summary>Attaches an allocation to the payment of <paramref name="key"/> (new entity or existing id).</summary>
    private void SetPayment(PaymentAllocation allocation, long key)
    {
        var entity = PaymentEntity(key);
        if (entity != null)
            allocation.Payment = entity;
        else
            allocation.PaymentId = key;
    }

    private static LedgerRow RowOf(Transaction pay) => new()
    {
        InvoiceId = pay.InvoiceId,
        ProjectId = pay.ProjectId,
        ScheduleId = pay.ScheduleId,
        PayRegard = pay.PayRegard,
        Bed = pay.BedPrice,
        Bes = pay.BesPrice,
        RemainderToCredit = pay.RemainderToCredit,
        Date = pay.Date,
        MiladiDate = pay.MiladiDate
    };

    /// <summary>
    /// Splits a payment created in this command across invoices (see <see cref="FamilyLedger.PlanReceipt"/>) and records
    /// the allocations. <paramref name="strict"/>: staff submits that sent an allocation are refused on an unresolved
    /// excess; everything else defaults (the gateway already has the money and is never refused).
    /// </summary>
    public Result AllocateReceipt(Transaction pay, PaymentAllocationRequest allocation, bool strict)
    {
        if (pay.FamilyId != FamilyId)
            return Result.Invalid("پرداخت متعلق به این مشتری نیست");
        var plan = Ledger.PlanReceipt(pay.BesPrice, pay.PayRegard, pay.ProjectId, pay.InvoiceId, allocation, strict);
        if (plan.Failed)
            return Result.Invalid(plan.Error);

        Record(pay, plan);
        return Result.Ok();
    }

    /// <summary>
    /// <see cref="AllocateReceipt"/> for the receipts of one cheque batch (same customer, project, invoice and «بابت»):
    /// split on their total, see <see cref="FamilyLedger.PlanReceiptBatch"/>.
    /// </summary>
    public Result AllocateReceiptBatch(IReadOnlyList<Transaction> pays, PaymentAllocationRequest allocation, bool strict)
    {
        if (pays.Any(p => p.FamilyId != FamilyId))
            return Result.Invalid("پرداخت متعلق به این مشتری نیست");
        var first = pays[0];
        var plans = Ledger.PlanReceiptBatch(pays.Select(p => p.BesPrice).ToList(), first.PayRegard, first.ProjectId,
            first.InvoiceId, allocation, strict);
        if (plans[0].Failed)
            return Result.Invalid(plans[0].Error);

        for (var i = 0; i < pays.Count; i++)
            Record(pays[i], plans[i]);
        return Result.Ok();
    }

    private void Record(Transaction pay, ReceiptPlan plan)
    {
        pay.RemainderToCredit = plan.RemainderToCredit;
        var key = Ledger.RegisterNewReceipt(RowOf(pay));
        _newPayments[key] = pay;
        foreach (var a in plan.Allocations)
        {
            var row = NewAllocation(PaymentAllocationKinds.Receipt, a.Amount);
            row.Payment = pay;
            row.InvoiceId = a.InvoiceId;
            _uow.PaymentAllocations.Add(row);
            Ledger.RegisterAllocation(key, a.InvoiceId, a.Amount);
        }
    }

    /// <summary>Checks a payment of <paramref name="amount"/> could be split as requested (no changes).</summary>
    public Result ValidateReceipt(decimal amount, PayRegards payRegard, long? projectId, long? invoiceId, PaymentAllocationRequest allocation)
    {
        var plan = Ledger.PlanReceipt(amount, payRegard, projectId, invoiceId, allocation, strict: allocation != null);
        return plan.Failed ? Result.Invalid(plan.Error) : Result.Ok();
    }

    /// <summary>Uses free credit for a project / invoice (Finance/ApplyCredit).</summary>
    public async Task<Result<decimal>> ApplyCreditAsync(decimal amount, long? projectId, long? invoiceId, CancellationToken ct)
    {
        var planned = Ledger.PlanApplyCredit(amount, projectId, invoiceId);
        if (!planned.Success)
            return planned.Failed<decimal>();
        foreach (var a in planned.Data)
            AddInvoiceAllocation(a.PaymentKey, a.InvoiceId, a.Amount, PaymentAllocationKinds.CreditApplied);
        Audit(FinancialAuditActions.ApplyCredit, amount, projectId, invoiceId, null, null, planned.Data);
        await Task.CompletedTask;
        return Result<decimal>.Ok(planned.Data.Sum(x => x.Amount));
    }

    /// <summary>Credits picked on a new invoice (unsaved entity) — <c>Invoice/Create applyCredits</c>.</summary>
    public Result<decimal> ApplyCreditsToNewInvoice(Invoice invoice, decimal payable, IEnumerable<(long PaymentId, decimal Amount)> picks)
    {
        var planned = Ledger.PlanInvoiceCredits(invoice.ProjectId, payable, picks);
        if (!planned.Success)
            return planned.Failed<decimal>();
        foreach (var (key, amount) in planned.Data)
        {
            var row = NewAllocation(PaymentAllocationKinds.CreditApplied, amount);
            SetPayment(row, key);
            row.Invoice = invoice;
            _uow.PaymentAllocations.Add(row);
            Ledger.RegisterAllocation(key, null, amount);
        }
        var total = planned.Data.Sum(x => x.Amount);
        if (total > 0)
        {
            _uow.FinancialAuditLogs.Add(new FinancialAuditLog
            {
                TenantId = _tenantId,
                CreatedById = _actorId ?? 0,
                Action = FinancialAuditActions.InvoiceCreditApplied,
                FamilyId = FamilyId,
                ProjectId = invoice.ProjectId,
                Amount = total,
                DetailsJson = JsonSerializer.Serialize(planned.Data.Select(x => new { paymentId = x.PaymentKey, amount = x.Amount }), Json)
            });
        }
        return Result<decimal>.Ok(total);
    }

    /// <summary>Refund TO the customer from free credit (Finance/RefundCredit): the debit row plus its source allocations.</summary>
    public Result<Transaction> Refund(decimal amount, string date, DateTime miladi, long cashBankId, string reason, string priceUnit)
    {
        var planned = Ledger.PlanRefund(amount);
        if (!planned.Success)
            return planned.Failed<Transaction>();
        var refund = new Transaction
        {
            TenantId = _tenantId,
            FamilyId = FamilyId,
            BedPrice = amount,
            BesPrice = 0,
            PayRegard = PayRegards.CreditRefund,
            CashBankId = cashBankId,
            Date = date,
            MiladiDate = miladi,
            PriceUnit = priceUnit,
            Description = $"برگشت اعتبار به مشتری - {reason}"
        };
        _uow.Transactions.Add(refund);
        foreach (var (key, part) in planned.Data)
        {
            var row = NewAllocation(PaymentAllocationKinds.Refund, part);
            SetPayment(row, key);
            row.RefundTransaction = refund;
            _uow.PaymentAllocations.Add(row);
            Ledger.RegisterAllocation(key, null, part);
        }
        _uow.FinancialAuditLogs.Add(new FinancialAuditLog
        {
            TenantId = _tenantId,
            CreatedById = _actorId ?? 0,
            Action = FinancialAuditActions.RefundCredit,
            FamilyId = FamilyId,
            Amount = amount,
            Reason = reason,
            DetailsJson = JsonSerializer.Serialize(planned.Data.Select(x => new { paymentId = x.PaymentKey, amount = x.Amount }), Json)
        });
        return Result<Transaction>.Ok(refund);
    }

    /// <summary>
    /// An invoice's payable became <paramref name="newPayable"/> (0 when deleted). If less than paid, the surplus moves to
    /// the project's oldest unpaid invoices, else to the payer's free credit (no new field on Invoice/Update).
    /// </summary>
    public async Task<decimal> ReleaseInvoiceSurplusAsync(long invoiceId, decimal newPayable, string reason, CancellationToken ct)
    {
        var plan = Ledger.PlanRelease(invoiceId, newPayable);
        if (plan.Surplus <= 0)
            return 0;

        var ids = plan.Reductions.Select(r => r.AllocationId).ToList();
        var tracked = await _uow.PaymentAllocations.Where(a => ids.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
        foreach (var r in plan.Reductions)
        {
            if (!tracked.TryGetValue(r.AllocationId, out var row))
                continue;
            if (r.Amount >= row.Amount)
                _uow.PaymentAllocations.Remove(row); // soft delete — history stays
            else
                row.Amount -= r.Amount;
            Ledger.RegisterReduction(r.AllocationId, r.Amount);
        }
        foreach (var m in plan.Moves)
            AddInvoiceAllocation(m.PaymentKey, m.InvoiceId, m.Amount, PaymentAllocationKinds.Released);
        await SetRemainderToCreditAsync(plan.ToCredit, ct);

        Audit(FinancialAuditActions.InvoiceSurplusReleased, plan.Surplus, Ledger.Invoice(invoiceId)?.ProjectId, invoiceId, null, reason, plan.Moves);
        return plan.Surplus;
    }

    /// <summary>
    /// Releases every allocation of a payment that no longer counts (voided, deleted, cheque bounced/returned/deleted).
    /// <paramref name="allowRefunded"/>: false = refuse when part of the payment was refunded (void the refund first);
    /// a cheque bounce passes true — the money was never received, so the refund becomes the customer's debt.
    /// </summary>
    public async Task<Result> ReleasePaymentAsync(long paymentId, bool allowRefunded, CancellationToken ct)
    {
        var rows = await _uow.PaymentAllocations.Where(a => a.PaymentId == paymentId).ToListAsync(ct);
        if (!allowRefunded && rows.Any(r => r.RefundTransactionId != null))
            return Result.Conflict("بخشی از این پرداخت به مشتری برگشت داده شده است؛ ابتدا برگشت وجه مربوط را باطل کنید");
        foreach (var row in rows)
        {
            _uow.PaymentAllocations.Remove(row);
            Ledger.RegisterReduction(row.Id, row.Amount);
        }
        return Result.Ok();
    }

    /// <summary>Releases the source allocations of a refund (refund voided/deleted): the credit returns to its payments.</summary>
    public async Task ReleaseRefundAsync(long refundId, CancellationToken ct)
    {
        var rows = await _uow.PaymentAllocations.Where(a => a.RefundTransactionId == refundId).ToListAsync(ct);
        foreach (var row in rows)
        {
            _uow.PaymentAllocations.Remove(row);
            Ledger.RegisterReduction(row.Id, row.Amount);
        }
    }

    public void Audit(FinancialAuditActions action, decimal amount, long? projectId, long? invoiceId, long? transactionId, string reason,
        IEnumerable<PlannedAllocation> details = null)
    {
        _uow.FinancialAuditLogs.Add(new FinancialAuditLog
        {
            TenantId = _tenantId,
            CreatedById = _actorId ?? 0,
            Action = action,
            FamilyId = FamilyId,
            ProjectId = projectId,
            InvoiceId = invoiceId,
            TransactionId = transactionId,
            Amount = amount,
            Reason = reason,
            DetailsJson = details == null ? null
                : JsonSerializer.Serialize(details.Select(d => new { paymentId = d.PaymentKey, invoiceId = d.InvoiceId, amount = d.Amount }), Json)
        });
    }

    private void AddInvoiceAllocation(long paymentKey, long invoiceId, decimal amount, PaymentAllocationKinds kind)
    {
        var row = NewAllocation(kind, amount);
        SetPayment(row, paymentKey);
        row.InvoiceId = invoiceId;
        _uow.PaymentAllocations.Add(row);
        Ledger.RegisterAllocation(paymentKey, invoiceId, amount);
    }

    private async Task SetRemainderToCreditAsync(IReadOnlyCollection<long> keys, CancellationToken ct)
    {
        if (keys.Count == 0)
            return;
        foreach (var key in keys.Where(k => k < 0))
        {
            if (PaymentEntity(key) is { } entity)
                entity.RemainderToCredit = true;
            Ledger.RegisterRemainderToCredit(key, true);
        }
        var ids = keys.Where(k => k > 0).ToList();
        var payments = await _uow.Transactions.Where(t => ids.Contains(t.Id)).ToListAsync(ct);
        foreach (var payment in payments)
        {
            payment.RemainderToCredit = true;
            Ledger.RegisterRemainderToCredit(payment.Id, true);
        }
    }
}
