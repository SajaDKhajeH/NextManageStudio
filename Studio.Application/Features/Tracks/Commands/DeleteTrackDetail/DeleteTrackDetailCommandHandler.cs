using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Tracks.Commands.DeleteTrackDetail;

public class DeleteTrackDetailCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
    : IRequestHandler<DeleteTrackDetailCommand, Result>
{
    public async Task<Result> Handle(DeleteTrackDetailCommand request, CancellationToken ct)
    {
        var detail = await uow.TrackDetails
            .Include(x => x.Track)
            .FirstOrDefaultAsync(x => x.Id == request.detailId, ct);
        if (detail == null)
            return Result.Failed("سابقه پیگیری یافت نشد");
        if (detail.Track.IsCaseClosed)
            return Result.Failed("این پرونده بسته شده است");
        if (detail.CreatedById != currentUserService.UserId && currentUserService.Role != Studio.Domain.Enums.Roles.Admin)
            return Result.Failed("شما مجاز به حذف این سابقه پیگیری نیستید");

        uow.TrackDetails.Remove(detail);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok("سابقه پیگیری حذف شد");
    }
}
