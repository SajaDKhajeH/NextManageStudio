namespace Studio.Application.Features.Reports.Queries.GetAppointmentsReport;

public class GetAppointmentsReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetAppointmentsReportQuery, Result<ReportPayloadDto>>
{
    private sealed class AppointmentFact
    {
        public long Id { get; set; }
        public string Date { get; set; }
        public long? HallId { get; set; }
        public string Hall { get; set; }
        public string Customer { get; set; }
        public int Duration { get; set; }
        public bool IsCanceled { get; set; }
        public string Registrar { get; set; }
    }

    public async Task<Result<ReportPayloadDto>> Handle(GetAppointmentsReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var from = period.FromJalali;
        var to = period.ToJalali;

        var schedules = uow.Schedules.AsNoTracking().Where(s => s.Date.CompareTo(from) >= 0 && s.Date.CompareTo(to) <= 0);
        if (request.HallId.HasValue)
        {
            var id = request.HallId.Value;
            schedules = schedules.Where(s => s.HallId == id);
        }
        if (request.Status == ReportRules.Canceled)
            schedules = schedules.Where(s => s.IsCanceled);
        else if (request.Status == ReportRules.Registered)
            schedules = schedules.Where(s => !s.IsCanceled);
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
            schedules = schedules.Where(s => s.Family.Title.Contains(search));

        var facts = schedules.Select(s => new AppointmentFact
        {
            Id = s.Id,
            Date = s.Date,
            HallId = s.HallId,
            Hall = s.Hall != null ? s.Hall.Title : null,
            Customer = s.Family.Title,
            Duration = s.Duration,
            IsCanceled = s.IsCanceled,
            Registrar = s.Scheduler != null ? s.Scheduler.FirstName + " " + s.Scheduler.LastName : s.CreatedBy.FirstName + " " + s.CreatedBy.LastName
        });

        var total = await facts.CountAsync(ct);

        // KPIs / trend / split: real (not cancelled) bookings, unless the user asked for the cancelled ones.
        var counted = request.Status == ReportRules.Canceled ? facts : facts.Where(f => !f.IsCanceled);
        var bookings = await counted.CountAsync(ct);
        var minutes = await counted.SumAsync(f => f.Duration, ct);
        var halls = await counted.Where(f => f.HallId != null).Select(f => f.HallId).Distinct().CountAsync(ct);

        var chartFacts = counted.Select(f => new JalaliFact { Date = f.Date, Value = 1, Category = f.Hall });
        var trend = await ReportAggregates.TrendAsync(chartFacts, period, "تعداد نوبت", ct);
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
                ReportAggregates.Kpi("bookings", bookings),
                ReportAggregates.Kpi("minutes", minutes),
                ReportAggregates.Kpi("hours", Math.Round(minutes / 60m, 1)),
                ReportAggregates.Kpi("uniqueHall", halls)
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new AppointmentReportRowDto
            {
                Date = f.Date,
                Hall = f.Hall,
                Customer = f.Customer,
                Duration = f.Duration,
                AppointmentStatus = f.IsCanceled ? ReportRules.Canceled : ReportRules.Registered,
                Registrar = f.Registrar
            }).ToList()
        });
    }
}
