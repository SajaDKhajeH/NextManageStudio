namespace Studio.Application.Features.Reports.Queries.GetTrackingReport;

public class GetTrackingReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTrackingReportQuery, Result<ReportPayloadDto>>
{
    private sealed class TrackFact
    {
        public long Id { get; set; }
        public DateTime Created { get; set; }
        public string Customer { get; set; }
        public string Type { get; set; }
        public bool Closed { get; set; }
        public bool Success { get; set; }
        public string LastDate { get; set; }
        public string Assignee { get; set; }
    }

    public async Task<Result<ReportPayloadDto>> Handle(GetTrackingReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var fromDate = period.FromGregorian;
        var toDate = period.ToGregorianExclusive;

        var tracks = uow.Tracks.AsNoTracking().Where(t => t.CreationTime >= fromDate && t.CreationTime < toDate);
        if (request.TypeId.HasValue)
        {
            var id = request.TypeId.Value;
            tracks = tracks.Where(t => t.TypeId == id);
        }
        if (request.Status == ReportRules.TrackOpen)
            tracks = tracks.Where(t => !t.IsCaseClosed);
        else if (request.Status == ReportRules.TrackClosed)
            tracks = tracks.Where(t => t.IsCaseClosed);
        if (request.Result == ReportRules.TrackSuccess)
            tracks = tracks.Where(t => t.IsCaseClosed && t.CloseSuccess);
        else if (request.Result == ReportRules.TrackFailed)
            tracks = tracks.Where(t => t.IsCaseClosed && !t.CloseSuccess);
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
            tracks = tracks.Where(t => t.Family.Title.Contains(search) || t.Type.Title.Contains(search));

        var facts = tracks.Select(t => new TrackFact
        {
            Id = t.Id,
            Created = t.CreationTime,
            Customer = t.Family.Title,
            Type = t.Type.Title,
            Closed = t.IsCaseClosed,
            Success = t.CloseSuccess,
            LastDate = t.Details.OrderByDescending(d => d.MiladiDate).ThenByDescending(d => d.Id).Select(d => d.Date).FirstOrDefault(),
            Assignee = t.Details.OrderByDescending(d => d.MiladiDate).ThenByDescending(d => d.Id)
                           .Select(d => d.CreatedBy.FirstName + " " + d.CreatedBy.LastName).FirstOrDefault()
                       ?? (t.ClosedBy != null ? t.ClosedBy.FirstName + " " + t.ClosedBy.LastName : null)
        });

        var total = await facts.CountAsync(ct);
        var open = await facts.CountAsync(f => !f.Closed, ct);
        var success = await facts.CountAsync(f => f.Closed && f.Success, ct);

        var chartFacts = facts.Select(f => new GregorianFact
        {
            Day = f.Created,
            Value = 1,
            Category = f.Closed ? ReportRules.TrackClosed : ReportRules.TrackOpen
        });
        var trend = await ReportAggregates.TrendAsync(chartFacts, period, "پرونده پیگیری", ct);
        var breakdown = ReportPeriod.BuildBreakdown(
        [
            (ReportRules.TrackOpen, open),
            (ReportRules.TrackClosed, total - open)
        ]);

        var rows = await facts
            .OrderByDescending(f => f.Created).ThenByDescending(f => f.Id)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return Result<ReportPayloadDto>.Ok(new ReportPayloadDto
        {
            Total = total,
            Kpis =
            [
                ReportAggregates.Kpi("followups", total),
                ReportAggregates.Kpi("openCount", open),
                ReportAggregates.Kpi("closedCount", total - open),
                ReportAggregates.Kpi("successCount", success)
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new TrackingReportRowDto
            {
                Customer = f.Customer,
                TrackingType = f.Type,
                TrackingStatus = f.Closed ? ReportRules.TrackClosed : ReportRules.TrackOpen,
                Result = !f.Closed ? null : f.Success ? ReportRules.TrackSuccess : ReportRules.TrackFailed,
                LastDate = f.LastDate,
                Assignee = f.Assignee
            }).ToList()
        });
    }
}
