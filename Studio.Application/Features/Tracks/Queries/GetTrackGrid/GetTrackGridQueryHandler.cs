using Studio.Application.Features.Tracks.Commands;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Queries.GetTrackGrid;

/// <summary>
/// APP-402: filters, count and paging run in SQL on a no-tracking projection (was: every track of the tenant with all
/// details loaded and tracked, then filtered and paged in memory; in-memory <c>Contains</c> threw on null titles).
/// </summary>
public class GetTrackGridQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTrackGridQuery, PaginatedResultDto<TrackRowDto>>
{
    public async Task<PaginatedResultDto<TrackRowDto>> Handle(GetTrackGridQuery request, CancellationToken ct)
    {
        var tracks = uow.Tracks.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.family) && long.TryParse(request.family, out var familyId))
            tracks = tracks.Where(x => x.FamilyId == familyId);

        if (!string.IsNullOrWhiteSpace(request.Type) && long.TryParse(request.Type, out var typeId))
            tracks = tracks.Where(x => x.TypeId == typeId);

        if (!string.IsNullOrWhiteSpace(request.ReasonFailure) && long.TryParse(request.ReasonFailure, out var reasonId))
            tracks = tracks.Where(x => x.CloseReasonId == reasonId);

        var rows = tracks.Select(t => new
        {
            t.Id,
            FamilyTitle = t.Family.Title,
            TypeTitle = t.Type.Title,
            t.IsCaseClosed,
            t.CloseSuccess,
            t.CreationTime,
            CauserFirstName = t.CreatedBy.FirstName,
            CauserLastName = t.CreatedBy.LastName,
            Last = t.Details
                .OrderByDescending(d => d.Id)
                .Select(d => new
                {
                    d.CreatedById,
                    d.MiladiDate,
                    d.Date,
                    d.Time,
                    d.Desc,
                    CreatedByFirstName = d.CreatedBy.FirstName,
                    CreatedByLastName = d.CreatedBy.LastName
                })
                .FirstOrDefault()
        });

        if (!string.IsNullOrWhiteSpace(request.LastTrackBy) && long.TryParse(request.LastTrackBy, out var lastTrackById))
            rows = rows.Where(x => x.Last != null && x.Last.CreatedById == lastTrackById);

        if (!string.IsNullOrWhiteSpace(request.fromDate) && TrackDetailValidationRules.IsValidShamsiDate(request.fromDate))
        {
            var from = request.fromDate.ToMiladi().Date;
            rows = rows.Where(x => x.Last != null && x.Last.MiladiDate >= from);
        }
        if (!string.IsNullOrWhiteSpace(request.toDate) && TrackDetailValidationRules.IsValidShamsiDate(request.toDate))
        {
            var toExclusive = request.toDate.ToMiladi().Date.AddDays(1);
            rows = rows.Where(x => x.Last != null && x.Last.MiladiDate < toExclusive);
        }
        if (!string.IsNullOrWhiteSpace(request.searchText))
        {
            var search = request.searchText.Trim();
            rows = rows.Where(x =>
                x.FamilyTitle.Contains(search) ||
                x.TypeTitle.Contains(search) ||
                (x.Last != null && x.Last.Desc.Contains(search)));
        }

        var totalCount = await rows.CountAsync(ct);
        var pageSize = request.perPage > 0 ? request.perPage : 5;
        var page = request.page > 0 ? request.page : 1;

        var pageRows = await rows
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginatedResultDto<TrackRowDto>
        {
            Items = pageRows.Select(x => new TrackRowDto
            {
                TrackId = x.Id,
                FamilyTitle = x.FamilyTitle ?? "",
                TypeTitle = x.TypeTitle ?? "",
                StatusTitle = x.IsCaseClosed
                    ? (x.CloseSuccess ? "موفق" : "ناموفق")
                    : "در حال پیگیری",
                Causer = x.CauserFirstName == null && x.CauserLastName == null ? "" : $"{x.CauserFirstName} {x.CauserLastName}",
                CreationDateTime = $"{x.CreationTime.ToShamsi()} - {x.CreationTime:HH:mm}",
                LastTrackDateTime = x.Last == null ? "—" : $"{x.Last.Date} - {x.Last.Time}",
                LastTrackBy = x.Last == null || (x.Last.CreatedByFirstName == null && x.Last.CreatedByLastName == null)
                    ? "—"
                    : $"{x.Last.CreatedByFirstName} {x.Last.CreatedByLastName}",
                LastTrackById = x.Last?.CreatedById,
                LastTrackDesc = x.Last == null ? "هنوز پیگیری‌ای ثبت نشده است." : x.Last.Desc,
                IsCaseClosed = x.IsCaseClosed
            }).ToList(),
            PageIndex = page - 1,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
