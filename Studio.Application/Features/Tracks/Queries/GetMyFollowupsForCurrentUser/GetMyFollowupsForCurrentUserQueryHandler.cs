using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;

public class GetMyFollowupsForCurrentUserQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
    : IRequestHandler<GetMyFollowupsForCurrentUserQuery, Result<List<MyFollowupItemDto>>>
{
    public async Task<Result<List<MyFollowupItemDto>>> Handle(GetMyFollowupsForCurrentUserQuery request, CancellationToken ct)
    {
        if (currentUserService.UserId <= 0)
            return Result<List<MyFollowupItemDto>>.Failed("کاربر واردشده معتبر نیست");

        var today = DateTime.Today;

        var tracks = await uow.Tracks
            .Where(x => !x.IsCaseClosed)
            .Include(x => x.Type)
            .Include(x => x.Family)
                .ThenInclude(f => f.Father)
            .Include(x => x.Details)
                .ThenInclude(d => d.NextTrackBy)
            .ToListAsync(ct);

        var items = tracks
            .Select(x => new
            {
                Track = x,
                Last = x.Details.OrderByDescending(d => d.Id).FirstOrDefault()
            })
            .Where(x => x.Last != null &&
                        x.Last.NextTrackById == currentUserService.UserId &&
                        x.Last.NextMiladiDate.HasValue &&
                        x.Last.NextMiladiDate.Value.Date <= today)
            .OrderBy(x => x.Last.NextMiladiDate)
            .Select(x => new MyFollowupItemDto
            {
                TrackId = x.Track.Id,
                FamilyId = x.Track.FamilyId,
                FamilyTitle = x.Track.Family == null ? "" : x.Track.Family.Title,
                TypeTitle = x.Track.Type == null ? "" : x.Track.Type.Title,
                DetailId = x.Last.Id,
                NextDate = x.Last.NextDate,
                NextTime = x.Last.NextTime,
                NextTrackByName = x.Last.NextTrackBy == null ? "" : $"{x.Last.NextTrackBy.FirstName} {x.Last.NextTrackBy.LastName}",
                FatherPhone = x.Track.Family == null || x.Track.Family.Father == null ? "" : x.Track.Family.Father.Mobile,
                Desc = x.Last.Desc,
                LastTrackBy = x.Last.CreatedById,
                IsToday = x.Last.NextMiladiDate.Value.Date == today,
                IsOverdue = x.Last.NextMiladiDate.Value.Date < today,
                IsCompleted = false
            })
            .ToList();

        return Result<List<MyFollowupItemDto>>.Ok(items);
    }
}
