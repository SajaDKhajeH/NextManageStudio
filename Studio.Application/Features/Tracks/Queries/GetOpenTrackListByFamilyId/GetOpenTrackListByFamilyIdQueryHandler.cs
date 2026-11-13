using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Queries.GetOpenTrackListByFamilyId;

/// <summary>APP-402: no-tracking SQL projection with only the last detail of each track (was: every detail loaded).</summary>
public class GetOpenTrackListByFamilyIdQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetOpenTrackListByFamilyIdQuery, Result<List<OpenTrackRowDto>>>
{
    public async Task<Result<List<OpenTrackRowDto>>> Handle(GetOpenTrackListByFamilyIdQuery request, CancellationToken ct)
    {
        if (!long.TryParse(request.familyId, out var familyId) || familyId <= 0)
            return Result<List<OpenTrackRowDto>>.Failed("شناسه خانواده معتبر نیست");

        var tracks = await uow.Tracks
            .AsNoTracking()
            .Where(x => x.FamilyId == familyId && !x.IsCaseClosed)
            .OrderByDescending(x => x.Id)
            .Select(t => new
            {
                t.Id,
                t.FamilyId,
                TypeTitle = t.Type.Title,
                t.CreationTime,
                CauserFirstName = t.CreatedBy.FirstName,
                CauserLastName = t.CreatedBy.LastName,
                Last = t.Details
                    .OrderByDescending(d => d.Id)
                    .Select(d => new
                    {
                        d.CreatedById,
                        d.Desc,
                        d.Date,
                        d.Time,
                        d.NextDate,
                        d.NextTime,
                        CreatedByFirstName = d.CreatedBy.FirstName,
                        CreatedByLastName = d.CreatedBy.LastName
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        var rows = tracks.Select(x => new OpenTrackRowDto
        {
            TrackId = x.Id,
            FamilyId = x.FamilyId,
            TypeTitle = x.TypeTitle ?? "",
            CreationTime = $"{x.CreationTime.ToShamsi()} - {x.CreationTime:HH:mm}",
            CauserName = x.CauserFirstName == null && x.CauserLastName == null ? "" : $"{x.CauserFirstName} {x.CauserLastName}",
            LastTrackBy = x.Last?.CreatedById,
            LastTrackByName = x.Last == null || (x.Last.CreatedByFirstName == null && x.Last.CreatedByLastName == null)
                ? "—"
                : $"{x.Last.CreatedByFirstName} {x.Last.CreatedByLastName}",
            LastTrackDesc = x.Last == null ? "هنوز پیگیری‌ای ثبت نشده است." : x.Last.Desc,
            LastTrackDate = x.Last == null ? "—" : x.Last.Date,
            LastTrackTime = x.Last == null ? "—" : x.Last.Time,
            LastTrackNextDate = x.Last == null || string.IsNullOrWhiteSpace(x.Last.NextDate) ? "—" : x.Last.NextDate,
            LastTrackNextTime = x.Last == null || string.IsNullOrWhiteSpace(x.Last.NextTime) ? "—" : x.Last.NextTime
        }).ToList();

        return Result<List<OpenTrackRowDto>>.Ok(rows);
    }
}
