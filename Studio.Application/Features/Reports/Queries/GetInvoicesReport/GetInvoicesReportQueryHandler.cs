namespace Studio.Application.Features.Reports.Queries.GetInvoicesReport;

public class GetInvoicesReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetInvoicesReportQuery, Result<ReportPayloadDto>>
{
    private sealed class InvoiceFact
    {
        public long Id { get; set; }
        public long FamilyId { get; set; }
        public int Number { get; set; }
        public string Customer { get; set; }
        public string Date { get; set; }
        public decimal Amount { get; set; }
        public decimal Discount { get; set; }
        public decimal Debt { get; set; }
    }

    public async Task<Result<ReportPayloadDto>> Handle(GetInvoicesReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var from = period.FromJalali;
        var to = period.ToJalali;

        var invoices = uow.Invoices.AsNoTracking().Where(i => i.Date.CompareTo(from) >= 0 && i.Date.CompareTo(to) <= 0);
        if (request.ProjectTypeId.HasValue)
        {
            var typeId = request.ProjectTypeId.Value;
            invoices = invoices.Where(i => i.Project.ProjectProjectTypes.Any(t => t.ProjectTypeId == typeId));
        }
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            invoices = int.TryParse(search, out var number)
                ? invoices.Where(i => i.Family.Title.Contains(search) || i.InvoiceNumber == number)
                : invoices.Where(i => i.Family.Title.Contains(search));
        }

        var facts = invoices.Select(i => new InvoiceFact
        {
            Id = i.Id,
            FamilyId = i.FamilyId,
            Number = i.InvoiceNumber,
            Customer = i.Family.Title,
            Date = i.Date,
            Amount = i.SumPrice + i.TaxPrice,
            Discount = i.SumDiscount,
            // Same definition as the invoice list (GetInvoicesQueryHandler): the family's ledger balance.
            Debt = i.Family.Transactions.Sum(t => t.BedPrice - t.BesPrice)
        });
        if (request.PaymentStatus == ReportRules.Debtor)
            facts = facts.Where(f => f.Debt > 0);
        else if (request.PaymentStatus == ReportRules.PaidOff)
            facts = facts.Where(f => f.Debt <= 0);

        var total = await facts.CountAsync(ct);
        var finalSum = await facts.SumAsync(f => f.Amount - f.Discount, ct);
        var discountSum = await facts.SumAsync(f => f.Discount, ct);
        // The debt belongs to the customer, not the invoice: count each indebted customer once.
        var debtors = await facts.Where(f => f.Debt > 0).Select(f => new { f.FamilyId, f.Debt }).Distinct().ToListAsync(ct);
        var balance = debtors.GroupBy(d => d.FamilyId).Sum(g => g.Max(d => d.Debt));

        var chartFacts = facts.Select(f => new JalaliFact
        {
            Date = f.Date,
            Value = f.Amount - f.Discount,
            Category = f.Debt > 0 ? ReportRules.Debtor : ReportRules.PaidOff
        });
        var trend = await ReportAggregates.TrendAsync(chartFacts, period, "مبلغ فاکتورها", ct);
        var breakdown = await ReportAggregates.BreakdownAsync(chartFacts, ct);

        var rows = await facts
            .OrderByDescending(f => f.Date).ThenByDescending(f => f.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return Result<ReportPayloadDto>.Ok(new ReportPayloadDto
        {
            Total = total,
            Kpis =
            [
                ReportAggregates.Kpi("invoiceValue", finalSum),
                ReportAggregates.Kpi("discount", discountSum),
                ReportAggregates.Kpi("balance", balance),
                ReportAggregates.Kpi("invoiceCount", total)
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new InvoiceReportRowDto
            {
                Code = f.Number.ToString(),
                Customer = f.Customer,
                Date = f.Date,
                Amount = f.Amount,
                Discount = f.Discount,
                InvoiceValue = f.Amount - f.Discount,
                Balance = Math.Max(0, f.Debt)
            }).ToList()
        });
    }
}
