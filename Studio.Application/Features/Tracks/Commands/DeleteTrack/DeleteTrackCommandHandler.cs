namespace Studio.Application.Features.Tracks.Commands.DeleteTrack;

public class DeleteTrackCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteTrackCommand, Result>
{
    public async Task<Result> Handle(DeleteTrackCommand request, CancellationToken ct)
    {
        var track = await uow.Tracks.FindAsync(request.trackId, ct);
        if (track == null)
            return Result.Failed("پرونده یافت نشد");

        uow.Tracks.Remove(track);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok("حذف با موفقیت انجام شد");
    }
}
