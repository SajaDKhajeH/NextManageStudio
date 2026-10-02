using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Commands.EditTrackDetail;

public class EditTrackDetailCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
    : IRequestHandler<EditTrackDetailCommand, Result>
{
    public async Task<Result> Handle(EditTrackDetailCommand request, CancellationToken ct)
    {
        var detailId = request.detailId > 0 ? request.detailId : request.trackDetailId;
        var detail = await uow.TrackDetails
            .Include(x => x.Track)
            .FirstOrDefaultAsync(x => x.Id == detailId && x.TrackId == request.trackId, ct);
        if (detail == null)
            return Result.Failed("سابقه پیگیری یافت نشد");
        if (detail.Track.IsCaseClosed)
            return Result.Failed("این پرونده بسته شده است");
        if (detail.CreatedById != currentUserService.UserId && currentUserService.Role != Domain.Enums.Roles.Admin)
            return Result.Failed("شما مجاز به ویرایش این سابقه پیگیری نیستید");

        long? nextTrackById = null;
        if (!string.IsNullOrWhiteSpace(request.td_nextResponsible))
        {
            nextTrackById = long.Parse(request.td_nextResponsible);
            var responsibleExists = await uow.Users.AnyAsync(x => x.Id == nextTrackById, ct);
            if (!responsibleExists)
                return Result.Failed("مسئول پیگیری بعدی یافت نشد");
        }

        detail.Desc = request.td_Desc;
        detail.Date = request.td_Date;
        detail.MiladiDate = request.td_Date.ToMiladi();
        detail.Time = request.td_Time;
        detail.NextDate = request.td_NextDate;
        detail.NextMiladiDate = string.IsNullOrWhiteSpace(request.td_NextDate) ? null : request.td_NextDate.ToMiladi();
        detail.NextTime = request.td_NextTime;
        detail.NextTrackById = nextTrackById;

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok("پیگیری با موفقیت ویرایش شد");
    }
}
