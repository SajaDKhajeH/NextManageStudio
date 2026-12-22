using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.Finance.Queries;

// Finance V3 read endpoints (contract: finan-dev-doc/BACKEND-API-FOR-CLAUDE-CODE.md §1, consumed by studio-finance-v3.js).
// Money in the tenant unit; balance > 0 = remaining, < 0 = prepayment. All reads are tenant-filtered and no-tracking.

#region DTOs

public class FinanceCustomerDto { public decimal TotalDebt { get; set; } public decimal FreeCredit { get; set; } }
public class FinanceTargetDto { public long Id { get; set; } public string Code { get; set; } public decimal Balance { get; set; } }
public class FinanceOpenInvoiceDto
{
    public long Id { get; set; }
    public string Code { get; set; }
    public string Date { get; set; }
    public long? ProjectId { get; set; }
    public string ProjectCode { get; set; }
    public decimal Balance { get; set; }
}
public class FinanceProjectBalanceDto { public long Id { get; set; } public string Code { get; set; } public string Title { get; set; } public decimal Balance { get; set; } }
public class PaymentContextDto
{
    public FinanceCustomerDto Customer { get; set; }
    public FinanceTargetDto Project { get; set; }
    public FinanceTargetDto Invoice { get; set; }
    public List<FinanceOpenInvoiceDto> OpenInvoices { get; set; } = new();
    public List<FinanceProjectBalanceDto> Projects { get; set; } = new();
}

public class InvoiceStatusPaymentDto
{
    public string Date { get; set; }
    public string PayType { get; set; }
    /// <summary><c>deposit</c> | <c>normal</c>.</summary>
    public string Kind { get; set; }
    public decimal Amount { get; set; }
    public decimal TotalAmount { get; set; }
    public bool IsVoided { get; set; }
}
public class InvoiceStatusDto
{
    public decimal Payable { get; set; }
    public decimal Paid { get; set; }
    public decimal Balance { get; set; }
    public List<InvoiceStatusPaymentDto> Payments { get; set; } = new();
}

public class AvailableCreditDto
{
    public long PaymentId { get; set; }
    public string Title { get; set; }
    public string Date { get; set; }
    public decimal Amount { get; set; }
    public bool IsSuggested { get; set; }
}

public class ProjectSummaryDto
{
    public decimal InvoicesTotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Payable { get; set; }
    public decimal Paid { get; set; }
    public decimal Balance { get; set; }
    public decimal FreeCredit { get; set; }
    public decimal CustomerDebt { get; set; }
}

public class CustomerStatementProjectDto
{
    public long? Id { get; set; }
    public string Code { get; set; }
    public string Title { get; set; }
    public decimal Payable { get; set; }
    public decimal Paid { get; set; }
    public decimal Balance { get; set; }
}
public class CustomerLedgerRowDto
{
    public string Date { get; set; }
    public string Title { get; set; }
    public string Target { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
    public bool IsVoided { get; set; }
}
public class CustomerStatementDto
{
    public decimal TotalPayable { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal ProjectsDebt { get; set; }
    public decimal PrepaymentAndCredit { get; set; }
    public decimal Net { get; set; }
    public decimal FreeCredit { get; set; }
    public List<CustomerStatementProjectDto> Projects { get; set; } = new();
    public List<CustomerLedgerRowDto> Ledger { get; set; } = new();
}

#endregion

#region Queries

public class GetPaymentContextQuery : IRequest<Result<PaymentContextDto>>
{
    public long? FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public long? InvoiceId { get; set; }
    public long? ScheduleId { get; set; }
    public bool IsScheduleDeposit { get; set; }
}

public class GetInvoiceStatusQuery : IRequest<Result<InvoiceStatusDto>> { public long InvoiceId { get; set; } }

public class GetAvailableCreditQuery : IRequest<Result<List<AvailableCreditDto>>>
{
    public long FamilyId { get; set; }
    public long? ProjectId { get; set; }
}

public class GetProjectSummaryQuery : IRequest<Result<ProjectSummaryDto>> { public long ProjectId { get; set; } }

public class GetCustomerStatementQuery : IRequest<Result<CustomerStatementDto>> { public long FamilyId { get; set; } }

#endregion

/// <summary>Shared text helpers for the finance read models.</summary>
internal static class FinanceText
{
    public static string ProjectCode(FamilyLedger l, long projectId) => l.ProjectInfo(projectId)?.Code ?? projectId.ToString();

    public static string ReceiptTitle(LedgerRow r)
        => r.PayRegard == PayRegards.ScheduleDeposit
            ? "بیعانه نوبت"
            : "دریافت وجه" + (string.IsNullOrWhiteSpace(r.PayType) ? "" : $" ({r.PayType})");

    /// <summary>«بابت» of a payment: invoices it pays, then where its remainder sits.</summary>
    public static string ReceiptTarget(FamilyLedger l, LedgerPayment p)
    {
        var parts = l.Allocations.Where(a => a.PaymentId == p.Key && a.InvoiceId != null)
            .Select(a => a.InvoiceId.Value).Distinct()
            .Select(id => l.Invoice(id) is { } inv ? "فاکتور #" + inv.Code : null)
            .Where(x => x != null).ToList();
        if (l.Allocations.Any(a => a.PaymentId == p.Key && a.RefundId != null))
            parts.Add("برگشت به مشتری");
        if (p.Remaining > 0)
            parts.Add(p.IsPrepayment ? "پیش‌پرداخت پروژه #" + ProjectCode(l, p.Row.ProjectId.Value) : "اعتبار آزاد");
        return string.Join("، ", parts);
    }
}

public class FinanceQueriesHandler(IStudioUnitOfWork uow) :
    IRequestHandler<GetPaymentContextQuery, Result<PaymentContextDto>>,
    IRequestHandler<GetInvoiceStatusQuery, Result<InvoiceStatusDto>>,
    IRequestHandler<GetAvailableCreditQuery, Result<List<AvailableCreditDto>>>,
    IRequestHandler<GetProjectSummaryQuery, Result<ProjectSummaryDto>>,
    IRequestHandler<GetCustomerStatementQuery, Result<CustomerStatementDto>>
{
    private const string FamilyNotFound = "مشتری یافت نشد";

    public async Task<Result<PaymentContextDto>> Handle(GetPaymentContextQuery q, CancellationToken ct)
    {
        long? familyId = q.FamilyId is > 0 ? q.FamilyId : null;
        long? projectId = q.ProjectId is > 0 ? q.ProjectId : null;
        long? invoiceId = q.InvoiceId is > 0 ? q.InvoiceId : null;
        long? scheduleId = q.ScheduleId is > 0 ? q.ScheduleId : null;

        if (invoiceId != null)
        {
            var inv = await uow.Invoices.AsNoTracking().Where(x => x.Id == invoiceId)
                .Select(x => new { x.FamilyId, x.ProjectId }).SingleOrDefaultAsync(ct);
            if (inv == null) return Result<PaymentContextDto>.NotFound("فاکتور یافت نشد");
            if (familyId != null && familyId != inv.FamilyId) return Result<PaymentContextDto>.Invalid("فاکتور متعلق به این مشتری نیست");
            familyId = inv.FamilyId;
            projectId ??= inv.ProjectId;
        }
        if (scheduleId != null)
        {
            var sch = await uow.Schedules.AsNoTracking().Where(x => x.Id == scheduleId)
                .Select(x => new { x.FamilyId, x.ProjectId }).SingleOrDefaultAsync(ct);
            if (sch == null) return Result<PaymentContextDto>.NotFound("نوبت یافت نشد");
            if (familyId != null && familyId != sch.FamilyId) return Result<PaymentContextDto>.Invalid("نوبت متعلق به این مشتری نیست");
            familyId = sch.FamilyId;
            projectId ??= sch.ProjectId;
        }
        if (projectId != null)
        {
            var projectFamily = await uow.Projects.AsNoTracking().Where(x => x.Id == projectId)
                .Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
            if (projectFamily == null) return Result<PaymentContextDto>.NotFound("پروژه یافت نشد");
            if (familyId != null && familyId != projectFamily) return Result<PaymentContextDto>.Invalid("پروژه متعلق به این مشتری نیست");
            familyId = projectFamily;
        }
        if (familyId == null || !await uow.Families.AnyAsync(x => x.Id == familyId, ct))
            return Result<PaymentContextDto>.NotFound(FamilyNotFound);

        var l = await FamilyLedgerReader.LoadAsync(uow, familyId.Value, ct);
        var dto = new PaymentContextDto
        {
            Customer = new FinanceCustomerDto { TotalDebt = l.ProjectsDebt, FreeCredit = l.FreeCredit },
            Project = projectId is { } pid
                ? new FinanceTargetDto { Id = pid, Code = FinanceText.ProjectCode(l, pid), Balance = l.ProjectBalance(pid) }
                : null,
            Invoice = invoiceId is { } iid && l.Invoice(iid) is { } invoice
                ? new FinanceTargetDto { Id = iid, Code = invoice.Code, Balance = invoice.Balance }
                : null,
            OpenInvoices = l.OpenInvoices.Select(i => new FinanceOpenInvoiceDto
            {
                Id = i.Id,
                Code = i.Code,
                Date = i.Info.Date,
                ProjectId = i.ProjectId,
                ProjectCode = i.ProjectId is { } ip ? FinanceText.ProjectCode(l, ip) : null,
                Balance = i.Balance
            }).ToList(),
            Projects = l.ProjectIds.Select(p => new FinanceProjectBalanceDto
            {
                Id = p,
                Code = FinanceText.ProjectCode(l, p),
                Title = l.ProjectInfo(p)?.Title,
                Balance = l.ProjectBalance(p)
            }).ToList()
        };
        return Result<PaymentContextDto>.Ok(dto);
    }

    public async Task<Result<InvoiceStatusDto>> Handle(GetInvoiceStatusQuery q, CancellationToken ct)
    {
        var familyId = await uow.Invoices.AsNoTracking().Where(x => x.Id == q.InvoiceId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
        if (familyId == null)
            return Result<InvoiceStatusDto>.NotFound("فاکتور یافت نشد");
        var l = await FamilyLedgerReader.LoadAsync(uow, familyId.Value, ct, withProjects: false);
        var invoice = l.Invoice(q.InvoiceId);
        var payments = l.Allocations.Where(a => a.InvoiceId == q.InvoiceId)
            .GroupBy(a => a.PaymentId)
            .Select(g => (Payment: l.Payment(g.Key), Amount: g.Sum(x => x.Amount)))
            .Where(x => x.Payment != null)
            .OrderBy(x => x.Payment.Row.MiladiDate).ThenBy(x => x.Payment.Key)
            .Select(x => new InvoiceStatusPaymentDto
            {
                Date = x.Payment.Row.Date,
                PayType = x.Payment.Row.PayType ?? x.Payment.Row.PayRegard.ToPersian(),
                Kind = x.Payment.Row.PayRegard == PayRegards.ScheduleDeposit ? "deposit" : "normal",
                Amount = x.Amount,
                TotalAmount = x.Payment.Amount,
                IsVoided = false
            }).ToList();
        return Result<InvoiceStatusDto>.Ok(new InvoiceStatusDto
        {
            Payable = invoice.Payable,
            Paid = invoice.Paid,
            Balance = invoice.Balance,
            Payments = payments
        });
    }

    public async Task<Result<List<AvailableCreditDto>>> Handle(GetAvailableCreditQuery q, CancellationToken ct)
    {
        if (!await uow.Families.AnyAsync(x => x.Id == q.FamilyId, ct))
            return Result<List<AvailableCreditDto>>.NotFound(FamilyNotFound);
        var projectId = q.ProjectId is > 0 ? q.ProjectId : null;
        var l = await FamilyLedgerReader.LoadAsync(uow, q.FamilyId, ct);
        if (projectId != null && !l.HasProject(projectId.Value))
            return Result<List<AvailableCreditDto>>.Invalid("پروژه متعلق به این مشتری نیست");

        var list = new List<AvailableCreditDto>();
        if (projectId is { } pid)
        {
            list.AddRange(l.PrepaymentSources(pid).Select(p => new AvailableCreditDto
            {
                PaymentId = p.Key,
                Title = p.Row.PayRegard == PayRegards.ScheduleDeposit ? "بیعانه نوبت" : "پیش‌پرداخت پروژه #" + FinanceText.ProjectCode(l, pid),
                Date = p.Row.Date,
                Amount = p.Remaining,
                IsSuggested = true
            }));
        }
        list.AddRange(l.UsableFreeSources().Select(x => new AvailableCreditDto
        {
            PaymentId = x.Payment.Key,
            Title = x.Payment.Row.PayRegard == PayRegards.ScheduleDeposit
                ? "بیعانه (اعتبار آزاد)"
                : x.Payment.Row.ProjectId is { } op ? "اضافه‌پرداخت پروژه #" + FinanceText.ProjectCode(l, op) : "اعتبار آزاد",
            Date = x.Payment.Row.Date,
            Amount = x.Usable,
            IsSuggested = false
        }));
        return Result<List<AvailableCreditDto>>.Ok(list);
    }

    public async Task<Result<ProjectSummaryDto>> Handle(GetProjectSummaryQuery q, CancellationToken ct)
    {
        var familyId = await uow.Projects.AsNoTracking().Where(x => x.Id == q.ProjectId).Select(x => (long?)x.FamilyId).SingleOrDefaultAsync(ct);
        if (familyId == null)
            return Result<ProjectSummaryDto>.NotFound("پروژه یافت نشد");
        var l = await FamilyLedgerReader.LoadAsync(uow, familyId.Value, ct, withProjects: false);
        var invoices = l.InvoicesOf(q.ProjectId).ToList();
        var payable = invoices.Sum(i => i.Payable);
        var balance = l.ProjectBalance(q.ProjectId);
        return Result<ProjectSummaryDto>.Ok(new ProjectSummaryDto
        {
            InvoicesTotal = invoices.Sum(i => i.Gross),
            Discount = invoices.Sum(i => i.Discount),
            Payable = payable,
            Paid = payable - balance,
            Balance = balance,
            FreeCredit = l.FreeCredit,
            CustomerDebt = l.ProjectsDebt
        });
    }

    public async Task<Result<CustomerStatementDto>> Handle(GetCustomerStatementQuery q, CancellationToken ct)
    {
        if (!await uow.Families.AnyAsync(x => x.Id == q.FamilyId, ct))
            return Result<CustomerStatementDto>.NotFound(FamilyNotFound);
        var l = await FamilyLedgerReader.LoadAsync(uow, q.FamilyId, ct);

        var projects = l.ProjectIds.Select(p =>
        {
            var payable = l.ProjectPayable(p);
            var balance = l.ProjectBalance(p);
            return new CustomerStatementProjectDto
            {
                Id = p,
                Code = FinanceText.ProjectCode(l, p),
                Title = l.ProjectInfo(p)?.Title,
                Payable = payable,
                Paid = payable - balance,
                Balance = balance
            };
        }).ToList();
        var noProject = l.Invoices.Where(i => i.ProjectId == null).ToList();
        if (noProject.Count > 0)
        {
            projects.Add(new CustomerStatementProjectDto
            {
                Id = null,
                Code = "",
                Title = "فاکتورهای بدون پروژه",
                Payable = noProject.Sum(i => i.Payable),
                Paid = noProject.Sum(i => i.Paid),
                Balance = noProject.Sum(i => i.Balance)
            });
        }

        // Statement rows: counter-entries are not shown; the row they cancel is shown as voided without effect.
        var ledger = new List<CustomerLedgerRowDto>();
        decimal running = 0;
        foreach (var r in l.Rows.Where(r => r.VoidOfId == null).OrderBy(r => r.MiladiDate).ThenBy(r => r.Id))
        {
            var amount = r.Bed - r.Bes;
            if (!r.IsVoided)
                running += amount;
            var invoice = r.InvoiceId is { } iid ? l.Invoice(iid) : null;
            string title, target = "";
            switch (r.PayRegard)
            {
                case PayRegards.InvoicePrice:
                    title = "فاکتور #" + (invoice?.Code ?? "-");
                    target = invoice?.ProjectId is { } ip ? "پروژه #" + FinanceText.ProjectCode(l, ip) : "";
                    break;
                case PayRegards.InvoiceDiscount:
                    title = "تخفیف فاکتور #" + (invoice?.Code ?? "-");
                    target = invoice?.ProjectId is { } dp ? "پروژه #" + FinanceText.ProjectCode(l, dp) : "";
                    break;
                case PayRegards.CreditRefund:
                    title = r.Description ?? PayRegards.CreditRefund.ToPersian();
                    target = "اعتبار آزاد";
                    break;
                default:
                    title = r.Bes < 0 ? (r.Description ?? "برگشت پرداخت") : FinanceText.ReceiptTitle(r);
                    if (l.Payment(r.Id) is { } p)
                        target = FinanceText.ReceiptTarget(l, p);
                    else if (r.IsVoided && !string.IsNullOrWhiteSpace(r.VoidReason))
                        target = "دلیل ابطال: " + r.VoidReason;
                    break;
            }
            ledger.Add(new CustomerLedgerRowDto
            {
                Date = r.Date,
                Title = title,
                Target = target,
                Debit = amount > 0 ? amount : 0,
                Credit = amount < 0 ? -amount : 0,
                Balance = running,
                IsVoided = r.IsVoided
            });
        }

        // Totals reconcile with the ledger: TotalPayable − TotalPaid = Net. Legacy rows outside invoices/payments land
        // on the side they belong to.
        var totalPayable = l.TotalPayable;
        var totalPaid = totalPayable - l.Net;
        return Result<CustomerStatementDto>.Ok(new CustomerStatementDto
        {
            TotalPayable = totalPaid < 0 ? totalPayable - totalPaid : totalPayable,
            TotalPaid = Math.Max(0, totalPaid),
            ProjectsDebt = l.ProjectsDebt,
            PrepaymentAndCredit = l.PrepaymentAndCredit,
            Net = l.Net,
            FreeCredit = l.FreeCredit,
            Projects = projects,
            Ledger = ledger
        });
    }
}
