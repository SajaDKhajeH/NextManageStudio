using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;

/// <summary>
/// APP-402: "my follow-ups due today or earlier" is filtered in SQL on the last detail of each open track (was: every
/// open track with every detail loaded on each dashboard load).
/// </summary>
public class GetMyFollowupsForCurrentUserQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
    : IRequestHandler<GetMyFollowupsForCurrentUserQuery, Result<List<MyFollowupItemDto>>>
{
    public async Task<Result<List<MyFollowupItemDto>>> Handle(GetMyFollowupsForCurrentUserQuery request, CancellationToken ct)
    {
        var userId = currentUserService.UserId;
        if (userId <= 0)
            return Result<List<MyFollowupItemDto>>.Failed("کاربر واردشده معتبر نیست");

        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var rows = await uow.Tracks
            .AsNoTracking()
            .Where(x => !x.IsCaseClosed)
            .Select(t => new
            {
                t.Id,
                t.FamilyId,
                FamilyTitle = t.Family.Title,
                TypeTitle = t.Type.Title,
                FatherPhone = t.Family.Father.Mobile,
                MotherPhone = t.Family.Mother.Mobile,
                Last = t.Details
                    .OrderByDescending(d => d.Id)
                    .Select(d => new
                    {
                        d.Id,
                        d.NextDate,
                        d.NextTime,
                        d.NextMiladiDate,
                        d.NextTrackById,
                        d.Desc,
                        d.CreatedById,
                        NextTrackByFirstName = d.NextTrackBy.FirstName,
                        NextTrackByLastName = d.NextTrackBy.LastName
                    })
                    .FirstOrDefault()
            })
            .Where(x => x.Last != null &&
                        x.Last.NextTrackById == userId &&
                        x.Last.NextMiladiDate != null &&
                        x.Last.NextMiladiDate < tomorrow)
            .OrderBy(x => x.Last.NextMiladiDate)
            .ToListAsync(ct);

        var items = rows.Select(x => new MyFollowupItemDto
        {
            TrackId = x.Id,
            FamilyId = x.FamilyId,
            FamilyTitle = x.FamilyTitle ?? "",
            TypeTitle = x.TypeTitle ?? "",
            DetailId = x.Last.Id,
            NextDate = x.Last.NextDate,
            NextTime = x.Last.NextTime,
            NextTrackByName = x.Last.NextTrackByFirstName == null && x.Last.NextTrackByLastName == null
                ? ""
                : $"{x.Last.NextTrackByFirstName} {x.Last.NextTrackByLastName}",
            // The one number the card shows: a family entered with the mother only has none for the father.
            FatherPhone = !string.IsNullOrEmpty(x.FatherPhone) ? x.FatherPhone : x.MotherPhone ?? "",
            Desc = x.Last.Desc,
            LastTrackBy = x.Last.CreatedById,
            IsToday = x.Last.NextMiladiDate.Value.Date == today,
            IsOverdue = x.Last.NextMiladiDate.Value.Date < today,
            IsCompleted = false
        }).ToList();

        return Result<List<MyFollowupItemDto>>.Ok(items);
    }
}
