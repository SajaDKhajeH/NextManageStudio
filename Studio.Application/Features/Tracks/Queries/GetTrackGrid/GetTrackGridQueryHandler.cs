using Studio.Application.Features.Tracks.Commands;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Queries.GetTrackGrid;

public class GetTrackGridQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTrackGridQuery, PaginatedResultDto<TrackRowDto>>
{
    public async Task<PaginatedResultDto<TrackRowDto>> Handle(GetTrackGridQuery request, CancellationToken ct)
    {
        var query = uow.Tracks
            .Include(x => x.Type)
            .Include(x => x.Family)
            .Include(x => x.CreatedBy)
            .Include(x => x.Details)
                .ThenInclude(d => d.CreatedBy)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.family) && long.TryParse(request.family, out var familyId))
            query = query.Where(x => x.FamilyId == familyId);

        if (!string.IsNullOrWhiteSpace(request.Type) && long.TryParse(request.Type, out var typeId))
            query = query.Where(x => x.TypeId == typeId);

        if (!string.IsNullOrWhiteSpace(request.ReasonFailure) && long.TryParse(request.ReasonFailure, out var reasonId))
            query = query.Where(x => x.CloseReasonId == reasonId);

        var tracks = await query.ToListAsync(ct);

        var rows = tracks.Select(x =>
        {
            var last = x.Details.OrderByDescending(d => d.Id).FirstOrDefault();
            return new { Track = x, Last = last };
        });

        if (!string.IsNullOrWhiteSpace(request.LastTrackBy) && long.TryParse(request.LastTrackBy, out var lastTrackById))
            rows = rows.Where(x => x.Last != null && x.Last.CreatedById == lastTrackById);

        if (!string.IsNullOrWhiteSpace(request.fromDate) && TrackDetailValidationRules.IsValidShamsiDate(request.fromDate))
        {
            var from = request.fromDate.ToMiladi().Date;
            rows = rows.Where(x => x.Last != null && x.Last.MiladiDate.Date >= from);
        }
        if (!string.IsNullOrWhiteSpace(request.toDate) && TrackDetailValidationRules.IsValidShamsiDate(request.toDate))
        {
            var to = request.toDate.ToMiladi().Date;
            rows = rows.Where(x => x.Last != null && x.Last.MiladiDate.Date <= to);
        }
        if (!string.IsNullOrWhiteSpace(request.searchText))
        {
            rows = rows.Where(x =>
                (x.Track.Family != null && x.Track.Family.Title.Contains(request.searchText)) ||
                (x.Track.Type != null && x.Track.Type.Title.Contains(request.searchText)) ||
                (x.Last != null && x.Last.Desc.Contains(request.searchText)));
        }

        var totalCount = rows.Count();
        var pageSize = request.perPage > 0 ? request.perPage : 5;
        var page = request.page > 0 ? request.page : 1;

        var pageRows = rows
            .OrderByDescending(x => x.Track.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new TrackRowDto
            {
                TrackId = x.Track.Id,
                FamilyTitle = x.Track.Family == null ? "" : x.Track.Family.Title,
                TypeTitle = x.Track.Type == null ? "" : x.Track.Type.Title,
                StatusTitle = x.Track.IsCaseClosed
                    ? (x.Track.CloseSuccess ? "موفق" : "ناموفق")
                    : "در حال پیگیری",
                Causer = x.Track.CreatedBy == null ? "" : $"{x.Track.CreatedBy.FirstName} {x.Track.CreatedBy.LastName}",
                CreationDateTime = $"{x.Track.CreationTime.ToShamsi()} - {x.Track.CreationTime:HH:mm}",
                LastTrackDateTime = x.Last == null ? "—" : $"{x.Last.Date} - {x.Last.Time}",
                LastTrackBy = x.Last == null || x.Last.CreatedBy == null ? "—" : $"{x.Last.CreatedBy.FirstName} {x.Last.CreatedBy.LastName}",
                LastTrackById = x.Last?.CreatedById,
                LastTrackDesc = x.Last == null ? "هنوز پیگیری‌ای ثبت نشده است." : x.Last.Desc,
                IsCaseClosed = x.Track.IsCaseClosed
            })
            .ToList();

        return new PaginatedResultDto<TrackRowDto>
        {
            Items = pageRows,
            PageIndex = page - 1,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
