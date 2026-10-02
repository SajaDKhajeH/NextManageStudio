using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Tracks.Commands.FinishedTrack;

public class FinishedTrackCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
    : IRequestHandler<FinishedTrackCommand, Result>
{
    public async Task<Result> Handle(FinishedTrackCommand request, CancellationToken ct)
    {
        var track = await uow.Tracks.FindAsync(request.trackId, ct);
        if (track == null)
            return Result.Failed("پرونده یافت نشد");
        if (track.IsCaseClosed)
            return Result.Failed("این پرونده قبلاً بسته شده است");

        var hasAnyDetail = await uow.TrackDetails.AnyAsync(x => x.TrackId == track.Id, ct);
        if (!hasAnyDetail)
            return Result.Failed("برای این پرونده هنوز پیگیری ثبت نشده است");

        long? reasonId = null;
        if (!request.success)
        {
            reasonId = long.Parse(request.reson);
            var isValidReason = await uow.Items.AnyAsync(x => x.Id == reasonId && x.CategoryId == (short)Categories.FailedProjectReason, ct);
            if (!isValidReason)
                return Result.Failed("علت عدم موفقیت معتبر نیست");
        }

        track.IsCaseClosed = true;
        track.CloseSuccess = request.success;
        track.CloseReasonId = reasonId;
        track.ClosedTime = DateTime.Now;
        track.ClosedById = currentUserService.UserId > 0 ? currentUserService.UserId : null;

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok(request.success ? "پرونده با موفقیت بسته شد" : "پرونده با نتیجه ناموفق بسته شد");
    }
}
