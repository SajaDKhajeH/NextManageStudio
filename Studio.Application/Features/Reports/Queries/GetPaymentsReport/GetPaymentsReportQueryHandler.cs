using Studio.Domain.Enums;

namespace Studio.Application.Features.Reports.Queries.GetPaymentsReport;

public class GetPaymentsReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetPaymentsReportQuery, Result<ReportPayloadDto>>
{
    private const string OnlineLabel = "آنلاین";
    private const string OnlineRegistrar = "پرداخت آنلاین";

    private sealed class PaymentFact
    {
        public long Id { get; set; }
        public string Customer { get; set; }
        public string Date { get; set; }
        public decimal Amount { get; set; }
        public bool IsOnline { get; set; }
        public string Method { get; set; }
        public string Registrar { get; set; }
        public string ProjectCode { get; set; }
    }

    public async Task<Result<ReportPayloadDto>> Handle(GetPaymentsReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var from = period.FromJalali;
        var to = period.ToJalali;
        PayRegards[] receipts = [PayRegards.CustomerPay, PayRegards.ScheduleDeposit]; // same set as the payments list

        var payments = uow.Transactions.AsNoTracking()
            .Where(t => receipts.Contains(t.PayRegard) && t.BesPrice != 0) // a cheque reversal is a negative credit: totals net out
            .Where(t => t.Date.CompareTo(from) >= 0 && t.Date.CompareTo(to) <= 0);
        if (request.PayTypeId.HasValue)
        {
            var id = request.PayTypeId.Value;
            payments = payments.Where(t => t.PayTypeId == id);
        }
        if (request.RegistrarId.HasValue)
        {
            var id = request.RegistrarId.Value;
            payments = payments.Where(t => t.CreatedById == id);
        }
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
            payments = payments.Where(t => t.Family.Title.Contains(search) || (t.TrackingCode != null && t.TrackingCode.Contains(search)));

        var facts = payments.Select(t => new PaymentFact
        {
            Id = t.Id,
            Customer = t.Family.Title,
            Date = t.Date,
            Amount = t.BesPrice,
            IsOnline = t.OnlinePaymentId != null,
            Method = t.PayType != null ? t.PayType.Title : (t.OnlinePaymentId != null ? OnlineLabel : null),
            Registrar = t.OnlinePaymentId != null ? OnlineRegistrar : t.CreatedBy.FirstName + " " + t.CreatedBy.LastName,
            ProjectCode = t.Project != null ? t.Project.Code : null
        });

        var total = await facts.CountAsync(ct);
        var sum = await facts.SumAsync(f => f.Amount, ct);
        var online = await facts.Where(f => f.IsOnline).SumAsync(f => f.Amount, ct);

        var chartFacts = facts.Select(f => new JalaliFact { Date = f.Date, Value = f.Amount, Category = f.Method });
        var trend = await ReportAggregates.TrendAsync(chartFacts, period, "مبلغ دریافتی", ct);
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
                ReportAggregates.Kpi("paymentCount", total),
                ReportAggregates.Kpi("inPerson", sum - online),
                ReportAggregates.Kpi("online", online)
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new PaymentReportRowDto
            {
                Customer = f.Customer,
                Date = f.Date,
                Amount = f.Amount,
                Method = f.Method,
                Registrar = f.Registrar,
                ProjectCode = f.ProjectCode
            }).ToList()
        });
    }
}
