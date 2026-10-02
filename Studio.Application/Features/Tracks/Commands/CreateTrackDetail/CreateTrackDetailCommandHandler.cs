using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Commands.CreateTrackDetail;

public class CreateTrackDetailCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateTrackDetailCommand, Result>
{
    public async Task<Result> Handle(CreateTrackDetailCommand request, CancellationToken ct)
    {
        var track = await uow.Tracks.FindAsync(request.trackId, ct);
        if (track == null)
            return Result.Failed("پرونده یافت نشد");
        if (track.IsCaseClosed)
            return Result.Failed("این پرونده بسته شده است");

        long? nextTrackById = null;
        if (!string.IsNullOrWhiteSpace(request.td_nextResponsible))
        {
            nextTrackById = long.Parse(request.td_nextResponsible);
            var responsibleExists = await uow.Users.AnyAsync(x => x.Id == nextTrackById, ct);
            if (!responsibleExists)
                return Result.Failed("مسئول پیگیری بعدی یافت نشد");
        }

        var detail = new TrackDetail
        {
            TrackId = request.trackId,
            Desc = request.td_Desc,
            Date = request.td_Date,
            MiladiDate = request.td_Date.ToMiladi(),
            Time = request.td_Time,
            NextDate = request.td_NextDate,
            NextMiladiDate = string.IsNullOrWhiteSpace(request.td_NextDate) ? null : request.td_NextDate.ToMiladi(),
            NextTime = request.td_NextTime,
            NextTrackById = nextTrackById
        };
        uow.TrackDetails.Add(detail);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok("پیگیری با موفقیت ثبت شد");
    }
}
