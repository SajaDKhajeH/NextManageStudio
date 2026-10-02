namespace Studio.Application.Features.Tracks.Queries.GetTrackDetailForEdit;

public class GetTrackDetailForEditQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTrackDetailForEditQuery, Result<TrackDetailEditDto>>
{
    public async Task<Result<TrackDetailEditDto>> Handle(GetTrackDetailForEditQuery request, CancellationToken ct)
    {
        if (request.detailId <= 0)
            return Result<TrackDetailEditDto>.Failed("شناسه سابقه پیگیری معتبر نیست");

        var detail = await uow.TrackDetails
            .Include(x => x.Track)
            .FirstOrDefaultAsync(x => x.Id == request.detailId, ct);
        if (detail == null)
            return Result<TrackDetailEditDto>.Failed("سابقه پیگیری یافت نشد");
        if (detail.Track.IsCaseClosed)
            return Result<TrackDetailEditDto>.Failed("این پرونده بسته شده است");

        return Result<TrackDetailEditDto>.Ok(new TrackDetailEditDto
        {
            ResponsibleId = detail.NextTrackById ?? 0,
            Desc = detail.Desc,
            Date = detail.Date,
            Time = detail.Time,
            NextDate = detail.NextDate,
            NextTime = detail.NextTime
        });
    }
}
