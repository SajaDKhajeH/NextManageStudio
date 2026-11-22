using Studio.Domain.Enums;

namespace Studio.Application.Features.Reports.Queries.GetChequesReport;

public class GetChequesReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetChequesReportQuery, Result<ReportPayloadDto>>
{
    // Effective status codes: the stored ChequeStatuses values, plus 5 for "pending but past its due date".
    private const byte Pending = (byte)ChequeStatuses.Pending;
    private const byte Cleared = (byte)ChequeStatuses.Cleared;
    private const byte Bounced = (byte)ChequeStatuses.Bounced;
    private const byte Returned = (byte)ChequeStatuses.Returned;
    private const byte Overdue = 5;

    private sealed class ChequeFact
    {
        public long Id { get; set; }
        public string Customer { get; set; }
        public string Number { get; set; }
        public string Owner { get; set; }
        public string Bank { get; set; }
        public decimal Amount { get; set; }
        public string DueDate { get; set; }
        public byte Status { get; set; }
    }

    internal static string Label(byte status) => status switch
    {
        Pending => ReportRules.ChequePending,
        Cleared => ReportRules.ChequeCleared,
        Overdue => ReportRules.ChequeOverdue,
        Bounced => ReportRules.ChequeBounced,
        Returned => ReportRules.ChequeReturned,
        _ => ReportRules.OtherLabel
    };

    internal static byte? Code(string label) => label switch
    {
        ReportRules.ChequePending => Pending,
        ReportRules.ChequeCleared => Cleared,
        ReportRules.ChequeOverdue => Overdue,
        ReportRules.ChequeBounced => Bounced,
        ReportRules.ChequeReturned => Returned,
        _ => null
    };

    public async Task<Result<ReportPayloadDto>> Handle(GetChequesReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var from = period.FromJalali;
        var to = period.ToJalali;
        var today = ReportRules.TodayJalali();

        var cheques = uow.Cheques.AsNoTracking().Where(c => c.DueDate.CompareTo(from) >= 0 && c.DueDate.CompareTo(to) <= 0);
        if (!string.IsNullOrWhiteSpace(request.Bank))
        {
            var bank = request.Bank.Trim();
            cheques = cheques.Where(c => c.BankName == bank);
        }
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            cheques = cheques.Where(c => c.Family.Title.Contains(search) || c.CheckNumber.Contains(search)
                                         || (c.OwnerName != null && c.OwnerName.Contains(search)));
        }

        var facts = cheques.Select(c => new ChequeFact
        {
            Id = c.Id,
            Customer = c.Family.Title,
            Number = c.CheckNumber,
            Owner = c.OwnerName,
            Bank = c.BankName,
            Amount = c.Amount,
            DueDate = c.DueDate,
            Status = c.Status == ChequeStatuses.Pending && c.DueDate.CompareTo(today) < 0 ? Overdue : (byte)c.Status
        });
        var statusCode = Code(request.Status);
        if (statusCode.HasValue)
        {
            var code = statusCode.Value;
            facts = facts.Where(f => f.Status == code);
        }

        var total = await facts.CountAsync(ct);
        var byStatus = await facts.GroupBy(f => f.Status).Select(g => new { Status = g.Key, Sum = g.Sum(f => f.Amount) }).ToListAsync(ct);
        decimal SumOf(byte status) => byStatus.Where(x => x.Status == status).Sum(x => x.Sum);

        var chartFacts = facts.Select(f => new JalaliFact { Date = f.DueDate, Value = f.Amount, Category = null });
        var trend = await ReportAggregates.TrendAsync(chartFacts, period, "مبلغ چک", ct);
        var breakdown = ReportPeriod.BuildBreakdown(byStatus.Select(x => (Label(x.Status), x.Sum)));

        var rows = await facts
            .OrderBy(f => f.DueDate).ThenBy(f => f.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return Result<ReportPayloadDto>.Ok(new ReportPayloadDto
        {
            Total = total,
            Kpis =
            [
                ReportAggregates.Kpi("amount", byStatus.Sum(x => x.Sum)),
                ReportAggregates.Kpi("pendingAmount", SumOf(Pending)),
                ReportAggregates.Kpi("overdueAmount", SumOf(Overdue)),
                ReportAggregates.Kpi("clearedAmount", SumOf(Cleared))
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new ChequeReportRowDto
            {
                Customer = f.Customer,
                ChequeNo = f.Number,
                Owner = f.Owner,
                Bank = f.Bank,
                Amount = f.Amount,
                DueDate = f.DueDate,
                ChequeStatus = Label(f.Status)
            }).ToList()
        });
    }
}
