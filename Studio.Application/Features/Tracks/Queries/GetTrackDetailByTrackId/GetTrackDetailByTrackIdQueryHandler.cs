namespace Studio.Application.Features.Tracks.Queries.GetTrackDetailByTrackId;

public class GetTrackDetailByTrackIdQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTrackDetailByTrackIdQuery, Result<List<TrackDetailRowDto>>>
{
    public async Task<Result<List<TrackDetailRowDto>>> Handle(GetTrackDetailByTrackIdQuery request, CancellationToken ct)
    {
        if (request.trackId <= 0)
            return Result<List<TrackDetailRowDto>>.Failed("شناسه پرونده معتبر نیست");

        var trackExists = await uow.Tracks.AnyAsync(x => x.Id == request.trackId, ct);
        if (!trackExists)
            return Result<List<TrackDetailRowDto>>.Failed("پرونده یافت نشد");

        var rows = await uow.TrackDetails
            .Where(x => x.TrackId == request.trackId)
            .OrderBy(x => x.Id)
            .Select(x => new TrackDetailRowDto
            {
                DetailId = x.Id,
                Date = x.Date,
                Time = x.Time,
                Desc = x.Desc,
                TrackByName = x.CreatedBy == null ? "" : $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
                NextDate = x.NextDate,
                NextTime = x.NextTime,
                NextTrackByName = x.NextTrackBy == null ? "" : $"{x.NextTrackBy.FirstName} {x.NextTrackBy.LastName}"
            })
            .ToListAsync(ct);

        return Result<List<TrackDetailRowDto>>.Ok(rows);
    }
}
