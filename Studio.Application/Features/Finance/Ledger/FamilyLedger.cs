using Studio.Domain.Enums;

namespace Studio.Application.Features.Finance.Ledger;

// ── Raw inputs (projections of the database rows; built by FamilyLedgerReader, or by hand in tests) ───────────────────

/// <summary>One <c>Transaction</c> row of the family (any kind).</summary>
public sealed class LedgerRow
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public long? InvoiceId { get; set; }
    public long? ProjectId { get; set; }
    public long? ScheduleId { get; set; }
    public PayRegards PayRegard { get; set; }
    public decimal Bed { get; set; }
    public decimal Bes { get; set; }
    public bool IsVoided { get; set; }
    public string VoidReason { get; set; }
    public long? VoidOfId { get; set; }
    public bool RemainderToCredit { get; set; }
    public long? OnlinePaymentId { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    public string PayType { get; set; }
    public string Description { get; set; }

    /// <summary>Same rule as <c>Transaction.IsAllocatableReceipt</c>.</summary>
    public bool IsReceipt => !IsVoided && VoidOfId == null && Bes > 0
                             && (PayRegard == PayRegards.CustomerPay || PayRegard == PayRegards.ScheduleDeposit);
}

public sealed class LedgerInvoiceInfo
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public int Number { get; set; }
    public string Date { get; set; }
    public DateTime DateMiladi { get; set; }
    public long? ProjectId { get; set; }
}

public sealed class LedgerAllocationRow
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public long PaymentId { get; set; }
    public long? InvoiceId { get; set; }
    public long? RefundId { get; set; }
    public decimal Amount { get; set; }
}

public sealed class LedgerProjectInfo
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public string Code { get; set; }
    public string Title { get; set; }
}

// ── Computed state ──────────────────────────────────────────────────────────────────────────────────────────────────

public sealed class LedgerInvoice
{
    public LedgerInvoiceInfo Info { get; init; }
    public long Id => Info.Id;
    public long? ProjectId => Info.ProjectId;
    public string Code => Info.Number.ToString();
    /// <summary>Invoice price row (with tax, before discount).</summary>
    public decimal Gross { get; set; }
    public decimal Discount { get; set; }
    /// <summary>Σ(Bed − Bes) of the invoice's own price/discount rows — the same amount the family debt counts.</summary>
    public decimal Payable => Gross - Discount;
    /// <summary>Σ active allocations to this invoice.</summary>
    public decimal Paid { get; set; }
    public decimal Balance => Payable - Paid;
}

public sealed class LedgerPayment
{
    /// <summary>Database id, or a negative temporary key for a payment created in the current command.</summary>
    public long Key { get; init; }
    public LedgerRow Row { get; init; }
    public decimal Amount => Row.Bes;
    /// <summary>Σ active allocations (invoices and refunds) drawn from this payment.</summary>
    public decimal Allocated { get; set; }
    public decimal Remaining => Amount - Allocated;
    public bool RemainderToCredit { get; set; }
    /// <summary>The remainder is a prepayment of <see cref="LedgerRow.ProjectId"/> (otherwise it is free credit).</summary>
    public bool IsPrepayment => Row.ProjectId != null && !RemainderToCredit;
}

/// <summary>A planned allocation: <paramref name="PaymentKey"/> pays <paramref name="Amount"/> of the invoice.</summary>
public readonly record struct PlannedAllocation(long PaymentKey, long InvoiceId, decimal Amount);

/// <summary>A planned reduction of an existing allocation row.</summary>
public readonly record struct PlannedReduction(long AllocationId, long PaymentKey, decimal Amount);

/// <summary>Allocation request of the payment commands (<c>allocation</c> field of Pay/Create, CreateChequeBatch, Notification/Create).</summary>
public class PaymentAllocationRequest
{
    /// <summary><c>deposit</c> | <c>project</c> | <c>invoice</c>.</summary>
    public string Mode { get; set; }
    /// <summary><c>null</c> | <c>credit</c> | <c>project</c>: where the part above the target's debt goes.</summary>
    public string ExcessTarget { get; set; }
    public long? ExcessProjectId { get; set; }
}

public sealed class ReceiptPlan
{
    public List<PlannedAllocation> Allocations { get; } = new();
    public bool RemainderToCredit { get; set; }
    public string Error { get; set; }
    public bool Failed => Error != null;
}

public sealed class ReleasePlan
{
    public List<PlannedReduction> Reductions { get; } = new();
    public List<PlannedAllocation> Moves { get; } = new();
    /// <summary>Payments whose released money had nowhere to go: their remainder becomes free credit.</summary>
    public HashSet<long> ToCredit { get; } = new();
    public decimal Surplus { get; set; }
}

/// <summary>
/// Finance V3: the financial status of ONE customer (family), per invoice / project / customer, computed from its ledger
/// rows and payment allocations. Pure: no EF, no I/O (unit-tested). Rules:
/// <list type="bullet">
/// <item>Invoice balance = its price − discount rows − Σ allocations to it.</item>
/// <item>The unallocated part of a payment is a prepayment of its project, unless it was sent to credit
/// (<c>RemainderToCredit</c>) or has no project: then it is free credit.</item>
/// <item>Project balance = Σ its invoice balances − its prepayment (&lt; 0 = prepayment).</item>
/// <item>Free credit is the residual against the ledger total, so <c>ProjectsDebt − PrepaymentAndCredit</c> always equals
/// Σ(BedPrice − BesPrice) — the number every existing page shows as the customer's debt.</item>
/// <item>Order is oldest first everywhere: invoices by date then id, payments by time then id.</item>
/// </list>
/// The planning methods change nothing; <c>Register*</c> methods update this in-memory state after a plan is persisted, so
/// several operations in one command (e.g. a batch of cheques) see each other.
/// </summary>
public sealed class FamilyLedger
{
    private readonly List<LedgerRow> _rows;
    private readonly Dictionary<long, LedgerInvoice> _invoices;
    private readonly Dictionary<long, LedgerPayment> _payments;
    private readonly List<LedgerAllocationRow> _allocations;
    private readonly Dictionary<long, LedgerProjectInfo> _projects;
    private long _nextTempKey = -1;

    public long FamilyId { get; }

    public FamilyLedger(long familyId,
        IEnumerable<LedgerRow> rows,
        IEnumerable<LedgerInvoiceInfo> invoices,
        IEnumerable<LedgerAllocationRow> allocations,
        IEnumerable<LedgerProjectInfo> projects = null)
    {
        FamilyId = familyId;
        _rows = rows.Where(r => r.FamilyId == familyId).ToList();
        _invoices = invoices.Where(i => i.FamilyId == familyId).ToDictionary(i => i.Id, i => new LedgerInvoice { Info = i });
        _projects = (projects ?? []).Where(p => p.FamilyId == familyId).ToDictionary(p => p.Id);

        foreach (var row in _rows)
        {
            if (row.InvoiceId is { } invoiceId && _invoices.TryGetValue(invoiceId, out var invoice))
            {
                if (row.PayRegard == PayRegards.InvoicePrice)
                    invoice.Gross += row.Bed - row.Bes;
                else if (row.PayRegard == PayRegards.InvoiceDiscount)
                    invoice.Discount += row.Bes - row.Bed;
            }
        }

        _payments = _rows.Where(r => r.IsReceipt)
            .ToDictionary(r => r.Id, r => new LedgerPayment { Key = r.Id, Row = r, RemainderToCredit = r.RemainderToCredit });

        _allocations = allocations.Where(a => _payments.ContainsKey(a.PaymentId)).ToList();
        foreach (var a in _allocations)
        {
            _payments[a.PaymentId].Allocated += a.Amount;
            if (a.InvoiceId is { } invoiceId && _invoices.TryGetValue(invoiceId, out var invoice))
                invoice.Paid += a.Amount;
        }
    }

    // ── Read side ──────────────────────────────────────────────────────────────────────────────────────────────────

    public IReadOnlyList<LedgerRow> Rows => _rows;
    /// <summary>Oldest first: Jalali date text (<c>yyyy/MM/dd</c>, sortable; <c>DateMiladi</c> is not maintained) then id.</summary>
    public IEnumerable<LedgerInvoice> Invoices => _invoices.Values.OrderBy(i => i.Info.Date ?? "", StringComparer.Ordinal).ThenBy(i => i.Id);
    public IEnumerable<LedgerPayment> Payments => _payments.Values.OrderBy(p => p.Row.MiladiDate).ThenBy(p => p.Key);
    public IReadOnlyList<LedgerAllocationRow> Allocations => _allocations;

    public LedgerInvoice Invoice(long id) => _invoices.GetValueOrDefault(id);
    public LedgerPayment Payment(long key) => _payments.GetValueOrDefault(key);
    public LedgerProjectInfo ProjectInfo(long id) => _projects.GetValueOrDefault(id);
    public bool HasProject(long id) => _projects.ContainsKey(id) || ProjectIds.Contains(id);

    /// <summary>Σ(BedPrice − BesPrice) of all rows — the customer's debt as the ledger has always shown it.</summary>
    public decimal Net => _rows.Sum(r => r.Bed - r.Bes);

    /// <summary>Every project the family has, or that one of its invoices / prepayments refers to.</summary>
    public IReadOnlyList<long> ProjectIds => _projects.Keys
        .Concat(_invoices.Values.Where(i => i.ProjectId != null).Select(i => i.ProjectId.Value))
        .Concat(_payments.Values.Where(p => p.IsPrepayment).Select(p => p.Row.ProjectId.Value))
        .Distinct().OrderBy(x => x).ToList();

    public IEnumerable<LedgerInvoice> OpenInvoices => Invoices.Where(i => i.Balance > 0);
    public IEnumerable<LedgerInvoice> OpenInvoicesOf(long projectId) => OpenInvoices.Where(i => i.ProjectId == projectId);
    public IEnumerable<LedgerInvoice> InvoicesOf(long projectId) => Invoices.Where(i => i.ProjectId == projectId);

    public decimal ProjectPrepayment(long projectId)
        => _payments.Values.Where(p => p.IsPrepayment && p.Row.ProjectId == projectId).Sum(p => p.Remaining);

    /// <summary>&gt; 0 remaining, &lt; 0 prepayment, 0 settled.</summary>
    public decimal ProjectBalance(long projectId)
        => InvoicesOf(projectId).Sum(i => i.Balance) - ProjectPrepayment(projectId);

    public decimal ProjectPayable(long projectId) => InvoicesOf(projectId).Sum(i => i.Payable);

    /// <summary>Balance of invoices that belong to no project.</summary>
    public decimal NoProjectInvoicesBalance => _invoices.Values.Where(i => i.ProjectId == null).Sum(i => i.Balance);

    /// <summary>Free credit as the residual against the ledger (may be negative when legacy rows owe more).</summary>
    public decimal FreeCreditSigned
        => _invoices.Values.Sum(i => i.Balance)
           - _payments.Values.Where(p => p.IsPrepayment).Sum(p => p.Remaining)
           - Net;

    public decimal FreeCredit => Math.Max(0, FreeCreditSigned);

    /// <summary>Debt of legacy ledger rows that belong to no invoice (counted in the customer debt).</summary>
    public decimal OtherDebt => Math.Max(0, -FreeCreditSigned);

    /// <summary>Σ unallocated remainders that are free credit (each can be traced to a payment).</summary>
    public decimal AttributableFreeCredit => _payments.Values.Where(p => !p.IsPrepayment).Sum(p => p.Remaining);

    /// <summary>What ApplyCredit / RefundCredit / applyCredits may use.</summary>
    public decimal UsableFreeCredit => Math.Min(AttributableFreeCredit, FreeCredit);

    public decimal ProjectsDebt
        => ProjectIds.Sum(p => Math.Max(0, ProjectBalance(p))) + Math.Max(0, NoProjectInvoicesBalance) + OtherDebt;

    public decimal PrepaymentAndCredit
        => ProjectIds.Sum(p => Math.Max(0, -ProjectBalance(p))) + Math.Max(0, -NoProjectInvoicesBalance) + FreeCredit;

    /// <summary>Equals <see cref="Net"/> (checked by tests).</summary>
    public decimal NetStatus => ProjectsDebt - PrepaymentAndCredit;

    public decimal TotalPayable => _invoices.Values.Sum(i => i.Payable);

    /// <summary>
    /// Free-credit payments with what each can still give, oldest first, capped to <see cref="UsableFreeCredit"/>
    /// (when legacy rows owe more, the cut is taken from the oldest payments).
    /// </summary>
    public List<(LedgerPayment Payment, decimal Usable)> UsableFreeSources()
    {
        var list = Payments.Where(p => !p.IsPrepayment && p.Remaining > 0).Select(p => (p, p.Remaining)).ToList();
        var cut = AttributableFreeCredit - UsableFreeCredit;
        for (var i = 0; i < list.Count && cut > 0; i++)
        {
            var take = Math.Min(list[i].Item2, cut);
            list[i] = (list[i].p, list[i].Item2 - take);
            cut -= take;
        }
        return list.Where(x => x.Item2 > 0).ToList();
    }

    /// <summary>Prepayment payments of a project with their remainder, oldest first.</summary>
    public List<LedgerPayment> PrepaymentSources(long projectId)
        => Payments.Where(p => p.IsPrepayment && p.Row.ProjectId == projectId && p.Remaining > 0).ToList();

    // ── Planning (pure) ────────────────────────────────────────────────────────────────────────────────────────────

    public const string ExcessNeedsTargetMessage =
        "مبلغ از بدهی این پروژه بیشتر است و مشتری بابت پروژه‌ی دیگری هم بدهکار است؛ مشخص کنید مبلغ اضافه بابت کدام پروژه است یا در اعتبار آزاد بماند";

    /// <summary>
    /// How a received payment is split (§ «بابت»). <paramref name="allocation"/> null = callers that do not send it
    /// (customer panel, old links, old clients): deposits stay deposits, any other payment settles the customer's
    /// debts oldest first (target invoice → its project → every invoice) like the family-level ledger did.
    /// <paramref name="strict"/>: refuse instead of defaulting (staff submits); the gateway confirm is never strict.
    /// </summary>
    public ReceiptPlan PlanReceipt(decimal amount, PayRegards payRegard, long? projectId, long? invoiceId,
        PaymentAllocationRequest allocation, bool strict, long paymentKey = 0)
    {
        var plan = new ReceiptPlan();
        if (amount <= 0)
            return plan;

        var invoice = invoiceId is { } iid ? Invoice(iid) : null;
        var currentProject = projectId ?? invoice?.ProjectId;
        var balances = _invoices.Values.ToDictionary(i => i.Id, i => i.Balance);
        var left = amount;

        void Take(IEnumerable<LedgerInvoice> targets)
        {
            foreach (var target in targets)
            {
                if (left <= 0)
                    return;
                var open = balances[target.Id];
                if (open <= 0)
                    continue;
                var take = Math.Min(open, left);
                balances[target.Id] = open - take;
                left -= take;
                plan.Allocations.Add(new PlannedAllocation(paymentKey, target.Id, take));
            }
        }

        var mode = allocation?.Mode?.Trim().ToLowerInvariant();
        if (allocation == null)
            mode = payRegard == PayRegards.ScheduleDeposit ? "deposit" : "legacy";

        switch (mode)
        {
            case "deposit":
                // A deposit is never split: it is a prepayment of its project (or free credit without one).
                plan.RemainderToCredit = false;
                return plan;

            case "legacy":
                if (invoice != null) Take([invoice]);
                if (currentProject is { } lp) Take(OpenInvoicesOf(lp));
                Take(OpenInvoices);
                plan.RemainderToCredit = false; // remainder: prepayment of the payment's project, else free credit
                return plan;

            case "invoice":
                if (invoice == null)
                {
                    if (strict) { plan.Error = "فاکتور این پرداخت مشخص نیست"; return plan; }
                    return PlanReceipt(amount, payRegard, projectId, invoiceId, null, false, paymentKey);
                }
                Take([invoice]);
                if (currentProject is { } ip) Take(OpenInvoicesOf(ip));
                break;

            case "project":
                if (currentProject == null)
                {
                    if (strict) { plan.Error = "پروژه این پرداخت مشخص نیست"; return plan; }
                    return PlanReceipt(amount, payRegard, projectId, invoiceId, null, false, paymentKey);
                }
                if (!OpenInvoicesOf(currentProject.Value).Any())
                {
                    // No unpaid invoice yet: the whole amount is this project's prepayment (used when an invoice is registered).
                    plan.RemainderToCredit = false;
                    return plan;
                }
                Take(OpenInvoicesOf(currentProject.Value));
                break;

            default:
                if (strict) { plan.Error = "نوع تخصیص پرداخت معتبر نیست"; return plan; }
                return PlanReceipt(amount, payRegard, projectId, invoiceId, null, false, paymentKey);
        }

        if (left <= 0)
            return plan;

        // Excess over the target's debt (§ excess rule).
        var target = allocation.ExcessTarget?.Trim().ToLowerInvariant();
        if (target == "project")
        {
            var excessProject = allocation.ExcessProjectId;
            if (excessProject == null || excessProject == currentProject || !HasProject(excessProject.Value))
            {
                if (strict) { plan.Error = "پروژه‌ی مقصد مبلغ اضافه معتبر نیست"; return plan; }
            }
            else
            {
                Take(OpenInvoicesOf(excessProject.Value));
            }
            plan.RemainderToCredit = true;
            return plan;
        }
        if (target == "credit")
        {
            plan.RemainderToCredit = true;
            return plan;
        }
        if (strict && ProjectIds.Any(p => p != currentProject && ProjectBalance(p) > 0))
        {
            plan.Error = ExcessNeedsTargetMessage;
            return plan;
        }
        plan.RemainderToCredit = true;
        return plan;
    }

    /// <summary>
    /// Splits several receipts that are ONE payment to the customer (a cheque batch): «بابت» and the excess rule apply to
    /// their total once, then the planned allocations are handed out to the receipts in order. Planning each receipt alone
    /// would turn every receipt after the target is paid into a prepayment of that project and ignore the excess target.
    /// Returns one plan per amount, in the same order.
    /// </summary>
    public List<ReceiptPlan> PlanReceiptBatch(IReadOnlyList<decimal> amounts, PayRegards payRegard, long? projectId,
        long? invoiceId, PaymentAllocationRequest allocation, bool strict)
    {
        var total = PlanReceipt(amounts.Sum(), payRegard, projectId, invoiceId, allocation, strict);
        var pending = new Queue<PlannedAllocation>(total.Allocations);
        var open = pending.Count > 0 ? pending.Peek().Amount : 0m;
        return amounts.Select(amount =>
        {
            var plan = new ReceiptPlan { Error = total.Error, RemainderToCredit = total.RemainderToCredit };
            var left = amount;
            while (left > 0 && pending.Count > 0)
            {
                var take = Math.Min(open, left);
                plan.Allocations.Add(pending.Peek() with { Amount = take });
                left -= take;
                open -= take;
                if (open > 0)
                    continue;
                pending.Dequeue();
                open = pending.Count > 0 ? pending.Peek().Amount : 0m;
            }
            return plan;
        }).ToList();
    }

    /// <summary>Free credit used for an invoice or for a project's unpaid invoices (oldest first). No new payment.</summary>
    public Result<List<PlannedAllocation>> PlanApplyCredit(decimal amount, long? projectId, long? invoiceId)
    {
        if (amount <= 0)
            return Result<List<PlannedAllocation>>.Invalid("مبلغ باید بزرگ‌تر از صفر باشد");
        if (amount > UsableFreeCredit)
            return Result<List<PlannedAllocation>>.Invalid($"مبلغ از اعتبار آزاد مشتری ({UsableFreeCredit:N0}) بیشتر است");

        List<LedgerInvoice> targets;
        decimal targetBalance;
        if (invoiceId is { } iid)
        {
            var invoice = Invoice(iid);
            if (invoice == null)
                return Result<List<PlannedAllocation>>.NotFound("فاکتور یافت نشد");
            targets = [invoice];
            targetBalance = invoice.Balance;
        }
        else if (projectId is { } pid)
        {
            targets = OpenInvoicesOf(pid).ToList();
            targetBalance = Math.Min(ProjectBalance(pid), targets.Sum(t => t.Balance));
        }
        else
        {
            return Result<List<PlannedAllocation>>.Invalid("پروژه یا فاکتور مقصد مشخص نیست");
        }

        if (targetBalance <= 0)
            return Result<List<PlannedAllocation>>.Invalid("این پروژه/فاکتور بدهی ندارد");
        if (amount > targetBalance)
            return Result<List<PlannedAllocation>>.Invalid($"مبلغ از مانده‌ی بدهی ({targetBalance:N0}) بیشتر است");

        return Result<List<PlannedAllocation>>.Ok(Match(UsableFreeSources(), targets, amount));
    }

    /// <summary>
    /// Credits picked on a new invoice (<c>applyCredits</c>): each must be free credit or a prepayment of the invoice's
    /// project; the total is capped at the invoice's payable (applied in the given order).
    /// </summary>
    public Result<List<(long PaymentKey, decimal Amount)>> PlanInvoiceCredits(long? invoiceProjectId, decimal payable,
        IEnumerable<(long PaymentId, decimal Amount)> picks)
    {
        var free = UsableFreeSources().ToDictionary(x => x.Payment.Key, x => x.Usable);
        // What each picked payment can still give: the same payment may be picked more than once.
        var remaining = new Dictionary<long, decimal>();
        var result = new List<(long, decimal)>();
        var left = payable;
        foreach (var (paymentId, requested) in picks)
        {
            if (requested <= 0)
                return Result<List<(long, decimal)>>.Invalid("مبلغ اعتبار انتخاب‌شده معتبر نیست");
            var payment = Payment(paymentId);
            if (payment == null)
                return Result<List<(long, decimal)>>.Invalid("اعتبار انتخاب‌شده متعلق به این مشتری نیست یا دیگر وجود ندارد");

            if (payment.IsPrepayment && payment.Row.ProjectId != invoiceProjectId)
                return Result<List<(long, decimal)>>.Invalid("پیش‌پرداخت پروژه‌ی دیگری را نمی‌توان روی این فاکتور استفاده کرد");
            if (!remaining.TryGetValue(paymentId, out var usable))
                usable = payment.IsPrepayment ? payment.Remaining : free.GetValueOrDefault(paymentId);
            var take = Math.Min(Math.Min(requested, usable), left);
            if (take <= 0)
                continue;
            remaining[paymentId] = usable - take;
            left -= take;
            result.Add((paymentId, take));
        }
        return Result<List<(long, decimal)>>.Ok(result);
    }

    /// <summary>The free-credit payments a refund of <paramref name="amount"/> draws from (oldest first).</summary>
    public Result<List<(long PaymentKey, decimal Amount)>> PlanRefund(decimal amount)
    {
        if (amount <= 0)
            return Result<List<(long, decimal)>>.Invalid("مبلغ برگشتی باید بزرگ‌تر از صفر باشد");
        if (amount > UsableFreeCredit)
            return Result<List<(long, decimal)>>.Invalid($"مبلغ برگشتی از اعتبار آزاد مشتری ({UsableFreeCredit:N0}) بیشتر است");
        var result = new List<(long, decimal)>();
        var left = amount;
        foreach (var (payment, usable) in UsableFreeSources())
        {
            if (left <= 0) break;
            var take = Math.Min(usable, left);
            result.Add((payment.Key, take));
            left -= take;
        }
        return Result<List<(long, decimal)>>.Ok(result);
    }

    /// <summary>
    /// An invoice's payable dropped to <paramref name="newPayable"/> (0 = deleted) below what was paid on it: the
    /// surplus is taken back from its newest allocations and moved to the project's oldest unpaid invoices; what is left
    /// becomes the paying customer's free credit.
    /// </summary>
    public ReleasePlan PlanRelease(long invoiceId, decimal newPayable, IReadOnlyCollection<long> excludeInvoiceIds = null)
    {
        var plan = new ReleasePlan();
        var invoice = Invoice(invoiceId);
        if (invoice == null)
            return plan;
        var surplus = invoice.Paid - Math.Max(0, newPayable);
        if (surplus <= 0)
            return plan;
        plan.Surplus = surplus;

        var freed = new List<(long PaymentKey, decimal Amount)>();
        foreach (var a in _allocations.Where(a => a.InvoiceId == invoiceId).OrderByDescending(a => a.Id))
        {
            if (surplus <= 0) break;
            var take = Math.Min(a.Amount, surplus);
            plan.Reductions.Add(new PlannedReduction(a.Id, a.PaymentId, take));
            freed.Add((a.PaymentId, take));
            surplus -= take;
        }

        var exclude = new HashSet<long>(excludeInvoiceIds ?? []) { invoiceId };
        var targets = invoice.ProjectId is { } pid
            ? OpenInvoicesOf(pid).Where(i => !exclude.Contains(i.Id)).ToList()
            : [];
        var sources = freed.GroupBy(f => f.PaymentKey)
            .Select(g => (Payment(g.Key), g.Sum(x => x.Amount)))
            .OrderBy(x => x.Item1.Row.MiladiDate).ThenBy(x => x.Item1.Key)
            .ToList();
        plan.Moves.AddRange(Match(sources, targets, sources.Sum(s => s.Item2)));

        var moved = plan.Moves.GroupBy(m => m.PaymentKey).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
        foreach (var (payment, amount) in sources)
            if (amount > moved.GetValueOrDefault(payment.Key))
                plan.ToCredit.Add(payment.Key);
        return plan;
    }

    /// <summary>Two-pointer FIFO: sources (oldest first) pay targets (oldest first) up to <paramref name="amount"/>.</summary>
    private static List<PlannedAllocation> Match(IEnumerable<(LedgerPayment Payment, decimal Usable)> sources,
        IEnumerable<LedgerInvoice> targets, decimal amount)
    {
        var result = new List<PlannedAllocation>();
        var targetList = targets.Select(t => (t.Id, Open: t.Balance)).Where(t => t.Open > 0).ToList();
        var ti = 0;
        foreach (var (payment, usable) in sources)
        {
            var have = Math.Min(usable, amount);
            while (have > 0 && ti < targetList.Count)
            {
                var (tid, open) = targetList[ti];
                var take = Math.Min(have, open);
                result.Add(new PlannedAllocation(payment.Key, tid, take));
                have -= take;
                amount -= take;
                open -= take;
                targetList[ti] = (tid, open);
                if (open <= 0) ti++;
            }
            if (amount <= 0 || ti >= targetList.Count) break;
        }
        return result;
    }

    // ── Register (keeps the in-memory state in step after a plan is persisted) ─────────────────────────────────────

    /// <summary>Adds a payment created in this command; returns its temporary key.</summary>
    public long RegisterNewReceipt(LedgerRow row)
    {
        var key = _nextTempKey--;
        row.Id = key;
        row.FamilyId = FamilyId;
        _rows.Add(row);
        if (row.IsReceipt)
            _payments[key] = new LedgerPayment { Key = key, Row = row, RemainderToCredit = row.RemainderToCredit };
        return key;
    }

    public void RegisterAllocation(long paymentKey, long? invoiceId, decimal amount, long allocationId = 0)
    {
        if (_payments.TryGetValue(paymentKey, out var payment))
            payment.Allocated += amount;
        if (invoiceId is { } iid && _invoices.TryGetValue(iid, out var invoice))
            invoice.Paid += amount;
        _allocations.Add(new LedgerAllocationRow { Id = allocationId, PaymentId = paymentKey, InvoiceId = invoiceId, Amount = amount });
    }

    public void RegisterReduction(long allocationId, decimal amount)
    {
        var row = _allocations.FirstOrDefault(a => a.Id == allocationId && allocationId != 0);
        if (row == null)
            return;
        row.Amount -= amount;
        if (_payments.TryGetValue(row.PaymentId, out var payment))
            payment.Allocated -= amount;
        if (row.InvoiceId is { } iid && _invoices.TryGetValue(iid, out var invoice))
            invoice.Paid -= amount;
        if (row.Amount <= 0)
            _allocations.Remove(row);
    }

    public void RegisterRemainderToCredit(long paymentKey, bool value)
    {
        if (_payments.TryGetValue(paymentKey, out var payment))
        {
            payment.RemainderToCredit = value;
            payment.Row.RemainderToCredit = value;
        }
    }

    /// <summary>A new invoice (created in this command) so later plans see it.</summary>
    public void RegisterInvoice(LedgerInvoiceInfo info, decimal gross, decimal discount)
    {
        info.FamilyId = FamilyId;
        _invoices[info.Id] = new LedgerInvoice { Info = info, Gross = gross, Discount = discount };
    }

    /// <summary>The payable of an invoice changed (invoice edit).</summary>
    public void RegisterInvoicePayable(long invoiceId, decimal gross, decimal discount)
    {
        if (_invoices.TryGetValue(invoiceId, out var invoice))
        {
            invoice.Gross = gross;
            invoice.Discount = discount;
        }
    }
}
