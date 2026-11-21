namespace Studio.Application.Features.Reports.Queries.GetExpensesReport;

public class GetExpensesReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetExpensesReportQuery, Result<ReportPayloadDto>>
{
    private sealed class ExpenseFact
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public string Type { get; set; }
        public decimal Amount { get; set; }
        public string Payer { get; set; }
        public string Receiver { get; set; }
        public string Method { get; set; }
    }

    public async Task<Result<ReportPayloadDto>> Handle(GetExpensesReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var from = period.FromJalali;
        var to = period.ToJalali;

        var costs = uow.Costs.AsNoTracking().Where(c => c.Date.CompareTo(from) >= 0 && c.Date.CompareTo(to) <= 0);
        if (request.ExpenseTypeId.HasValue)
        {
            var id = request.ExpenseTypeId.Value;
            costs = costs.Where(c => c.ExpenseTypeId == id);
        }
        if (request.PayerId.HasValue)
        {
            var id = request.PayerId.Value;
            costs = costs.Where(c => c.PayFromId == id);
        }
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            costs = costs.Where(c => c.ExpenseType.Title.Contains(search)
                                     || (c.Description != null && c.Description.Contains(search))
                                     || (c.TrackingCode != null && c.TrackingCode.Contains(search)));
        }

        var facts = costs.Select(c => new ExpenseFact
        {
            Id = c.Id,
            Date = c.Date,
            Type = c.ExpenseType.Title,
            Amount = c.Price,
            Payer = c.PayFrom.FirstName + " " + c.PayFrom.LastName,
            Receiver = c.PayTo != null ? c.PayTo.FirstName + " " + c.PayTo.LastName : null,
            Method = c.PayType.Title
        });

        var total = await facts.CountAsync(ct);
        var sum = await facts.SumAsync(f => f.Amount, ct);
        var max = total == 0 ? 0 : await facts.MaxAsync(f => f.Amount, ct);

        var chartFacts = facts.Select(f => new JalaliFact { Date = f.Date, Value = f.Amount, Category = f.Type });
        var trend = await ReportAggregates.TrendAsync(chartFacts, period, "مبلغ هزینه", ct);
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
                ReportAggregates.Kpi("amount", sum),
                ReportAggregates.Kpi("costCount", total),
                ReportAggregates.Kpi("avgCost", total == 0 ? 0 : Math.Round(sum / total, 0)),
                ReportAggregates.Kpi("maxCost", max)
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new ExpenseReportRowDto
            {
                Date = f.Date,
                ExpenseType = f.Type,
                Amount = f.Amount,
                Payer = f.Payer,
                Receiver = f.Receiver,
                Method = f.Method
            }).ToList()
        });
    }
}
