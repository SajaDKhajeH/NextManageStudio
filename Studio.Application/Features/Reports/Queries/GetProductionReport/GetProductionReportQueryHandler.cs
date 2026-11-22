namespace Studio.Application.Features.Reports.Queries.GetProductionReport;

public class GetProductionReportQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetProductionReportQuery, Result<ReportPayloadDto>>
{
    private const byte Photo = 1, Video = 2, Album = 3;
    private const byte Waiting = 1, Ongoing = 2, Ready = 3, Delivered = 4;

    private sealed class ProductionFact
    {
        public long ProjectId { get; set; }
        public byte Type { get; set; }
        public byte Stage { get; set; }
        public DateTime Created { get; set; }
        public string Code { get; set; }
        public string Customer { get; set; }
        public string DueDate { get; set; }
        public string Assignee { get; set; }
    }

    internal static string TypeLabel(byte type) => type switch
    {
        Photo => ReportRules.TypePhoto,
        Video => ReportRules.TypeVideo,
        Album => ReportRules.TypeAlbum,
        _ => ReportRules.OtherLabel
    };

    internal static byte? TypeCode(string label) => label switch
    {
        ReportRules.TypePhoto => Photo,
        ReportRules.TypeVideo => Video,
        ReportRules.TypeAlbum => Album,
        _ => null
    };

    internal static string StageLabel(byte stage) => stage switch
    {
        Waiting => ReportRules.StageWaiting,
        Ongoing => ReportRules.StageOngoing,
        Ready => ReportRules.StageReady,
        Delivered => ReportRules.StageDelivered,
        _ => ReportRules.OtherLabel
    };

    internal static byte? StageCode(string label) => label switch
    {
        ReportRules.StageWaiting => Waiting,
        ReportRules.StageOngoing => Ongoing,
        ReportRules.StageReady => Ready,
        ReportRules.StageDelivered => Delivered,
        _ => null
    };

    public async Task<Result<ReportPayloadDto>> Handle(GetProductionReportQuery request, CancellationToken ct)
    {
        var period = ReportPeriod.Create(request.Year, request.Month);
        var (pageIndex, pageSize) = ReportRules.NormalizePaging(request.PageIndex, request.PageSize);
        var fromDate = period.FromGregorian;
        var toDate = period.ToGregorianExclusive;
        var today = ReportRules.TodayJalali();
        var typeCode = TypeCode(request.Type);

        var projects = uow.Projects.AsNoTracking()
            .Where(p => !p.IsFailed && p.CreationTime >= fromDate && p.CreationTime < toDate);
        var search = request.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
            projects = projects.Where(p => p.Family.Title.Contains(search) || (p.Code != null && p.Code.Contains(search)));

        // Three pipelines with one shape; the same stage rule is applied to each.
        IQueryable<ProductionFact> Union()
        {
            var photos = typeCode is null or Photo
                ? projects.Where(p => p.ProjectTimes.Any(t => t.PhotosActive && t.Photos.Any())).Select(p => new ProductionFact
                {
                    ProjectId = p.Id,
                    Type = Photo,
                    Created = p.CreationTime,
                    Code = p.Code,
                    Customer = p.Family.Title,
                    Stage = p.Status.StepKey == Studio.Domain.Enums.ProjectStatuses.SuccessFinished ? Delivered
                        : p.DesignerStepId == null ? Waiting : p.DesignerStep.CustomerAgreement ? Ready : Ongoing,
                    DueDate = p.ProjectTimes.Where(t => t.PhotosActive).SelectMany(t => t.Photos)
                        .Where(x => x.DeliveryDate != null && x.DeliveryDate != "").Select(x => x.DeliveryDate).OrderBy(d => d).FirstOrDefault(),
                    Assignee = p.ProjectTimes.Where(t => t.PhotosActive).SelectMany(t => t.Photos)
                        .Where(x => x.Designer != null).Select(x => x.Designer.FirstName + " " + x.Designer.LastName).FirstOrDefault()
                })
                : null;
            var videos = typeCode is null or Video
                ? projects.Where(p => p.ProjectTimes.Any(t => t.VideosActive && t.Videos.Any())).Select(p => new ProductionFact
                {
                    ProjectId = p.Id,
                    Type = Video,
                    Created = p.CreationTime,
                    Code = p.Code,
                    Customer = p.Family.Title,
                    Stage = p.Status.StepKey == Studio.Domain.Enums.ProjectStatuses.SuccessFinished ? Delivered
                        : p.EditorStepId == null ? Waiting : p.EditorStep.CustomerAgreement ? Ready : Ongoing,
                    DueDate = p.ProjectTimes.Where(t => t.VideosActive).SelectMany(t => t.Videos)
                        .Where(x => x.DeliveryDate != null && x.DeliveryDate != "").Select(x => x.DeliveryDate).OrderBy(d => d).FirstOrDefault(),
                    Assignee = p.ProjectTimes.Where(t => t.VideosActive).SelectMany(t => t.Videos)
                        .Where(x => x.Editor != null).Select(x => x.Editor.FirstName + " " + x.Editor.LastName).FirstOrDefault()
                })
                : null;
            var albums = typeCode is null or Album
                ? projects.Where(p => p.ProjectTimes.Any(t => t.AlbumActive && t.Albums.Any())).Select(p => new ProductionFact
                {
                    ProjectId = p.Id,
                    Type = Album,
                    Created = p.CreationTime,
                    Code = p.Code,
                    Customer = p.Family.Title,
                    Stage = p.Status.StepKey == Studio.Domain.Enums.ProjectStatuses.SuccessFinished ? Delivered
                        : p.AlbumDesignerStepId == null ? Waiting : p.AlbumDesignerStep.CustomerAgreement ? Ready : Ongoing,
                    DueDate = p.ProjectTimes.Where(t => t.AlbumActive).SelectMany(t => t.Albums)
                        .Where(x => x.DeliveryDate != null && x.DeliveryDate != "").Select(x => x.DeliveryDate).OrderBy(d => d).FirstOrDefault(),
                    Assignee = p.ProjectTimes.Where(t => t.AlbumActive).SelectMany(t => t.Albums)
                        .Where(x => x.Designer != null).Select(x => x.Designer.FirstName + " " + x.Designer.LastName).FirstOrDefault()
                })
                : null;

            var parts = new[] { photos, videos, albums }.Where(x => x != null).ToList();
            return parts.Count == 0 ? photos ?? videos ?? albums : parts.Skip(1).Aggregate(parts[0], (acc, next) => acc.Concat(next));
        }

        var facts = Union();
        var stageCode = StageCode(request.Stage);
        if (stageCode.HasValue)
        {
            var stage = stageCode.Value;
            facts = facts.Where(f => f.Stage == stage);
        }

        var total = await facts.CountAsync(ct);
        var byStage = await facts.GroupBy(f => f.Stage).Select(g => new { Stage = g.Key, Count = g.Count() }).ToListAsync(ct);
        var overdue = await facts.CountAsync(f => f.Stage != Delivered && f.DueDate != null && f.DueDate.CompareTo(today) < 0, ct);
        int CountOf(byte stage) => byStage.Where(x => x.Stage == stage).Sum(x => x.Count);

        var byType = await facts.GroupBy(f => f.Type).Select(g => new { Type = g.Key, Count = g.Count() }).ToListAsync(ct);
        var breakdown = ReportPeriod.BuildBreakdown(byType.Select(x => (TypeLabel(x.Type), (decimal)x.Count)));
        var trend = await ReportAggregates.TrendAsync(
            facts.Select(f => new GregorianFact { Day = f.Created, Value = 1, Category = null }), period, "پروژه تولید", ct);

        var rows = await facts
            .OrderByDescending(f => f.Created).ThenByDescending(f => f.ProjectId).ThenBy(f => f.Type)
            .Skip(pageIndex * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return Result<ReportPayloadDto>.Ok(new ReportPayloadDto
        {
            Total = total,
            Kpis =
            [
                ReportAggregates.Kpi("projects", total),
                ReportAggregates.Kpi("readyCount", CountOf(Ready)),
                ReportAggregates.Kpi("overdueCount", overdue),
                ReportAggregates.Kpi("ongoingCount", CountOf(Ongoing))
            ],
            Trend = trend,
            Breakdown = breakdown,
            Rows = rows.Select(f => (object)new ProductionReportRowDto
            {
                Code = f.Code,
                Customer = f.Customer,
                ProductionType = TypeLabel(f.Type),
                ProductionStage = StageLabel(f.Stage),
                DueDate = f.DueDate,
                IsOverdue = f.Stage != Delivered && f.DueDate != null && f.DueDate.CompareTo(today) < 0 ? "بله" : "خیر",
                Assignee = f.Assignee
            }).ToList()
        });
    }
}
