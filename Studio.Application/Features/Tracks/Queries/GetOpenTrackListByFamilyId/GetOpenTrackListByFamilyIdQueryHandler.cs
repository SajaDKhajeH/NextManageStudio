using Studio.Shared.Extentions;
using TrackEntity = Studio.Domain.Entities.Track;

namespace Studio.Application.Features.Tracks.Queries.GetOpenTrackListByFamilyId;

public class GetOpenTrackListByFamilyIdQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetOpenTrackListByFamilyIdQuery, Result<List<OpenTrackRowDto>>>
{
    public async Task<Result<List<OpenTrackRowDto>>> Handle(GetOpenTrackListByFamilyIdQuery request, CancellationToken ct)
    {
        if (!long.TryParse(request.familyId, out var familyId) || familyId <= 0)
            return Result<List<OpenTrackRowDto>>.Failed("شناسه خانواده معتبر نیست");

        var tracks = await uow.Tracks
            .Where(x => x.FamilyId == familyId && !x.IsCaseClosed)
            .Include(x => x.Type)
            .Include(x => x.CreatedBy)
            .Include(x => x.Details)
                .ThenInclude(d => d.CreatedBy)
            .Include(x => x.Details)
                .ThenInclude(d => d.NextTrackBy)
            .ToListAsync(ct);

        var rows = tracks
            .OrderByDescending(x => x.Id)
            .Select(x =>
            {
                var last = x.Details.OrderByDescending(d => d.Id).FirstOrDefault();
                return new OpenTrackRowDto
                {
                    TrackId = x.Id,
                    FamilyId = x.FamilyId,
                    TypeTitle = x.Type == null ? "" : x.Type.Title,
                    CreationTime = $"{x.CreationTime.ToShamsi()} - {x.CreationTime:HH:mm}",
                    CauserName = x.CreatedBy == null ? "" : $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
                    LastTrackBy = last?.CreatedById,
                    LastTrackByName = last == null || last.CreatedBy == null ? "—" : $"{last.CreatedBy.FirstName} {last.CreatedBy.LastName}",
                    LastTrackDesc = last == null ? "هنوز پیگیری‌ای ثبت نشده است." : last.Desc,
                    LastTrackDate = last == null ? "—" : last.Date,
                    LastTrackTime = last == null ? "—" : last.Time,
                    LastTrackNextDate = last == null || string.IsNullOrWhiteSpace(last.NextDate) ? "—" : last.NextDate,
                    LastTrackNextTime = last == null || string.IsNullOrWhiteSpace(last.NextTime) ? "—" : last.NextTime
                };
            })
            .ToList();

        return Result<List<OpenTrackRowDto>>.Ok(rows);
    }
}
