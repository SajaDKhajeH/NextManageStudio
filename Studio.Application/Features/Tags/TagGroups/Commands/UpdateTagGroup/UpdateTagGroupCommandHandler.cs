namespace Studio.Application.Features.Tags.TagGroups.Commands.UpdateTagGroup;

public class UpdateTagGroupCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UpdateTagGroupCommand, Result>
{
    public async Task<Result> Handle(UpdateTagGroupCommand request, CancellationToken ct)
    {
        var tagGroup = await uow.TagGroups
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (tagGroup is null)
            return Result.Failed("گروه تگ یافت نشد");

        var duplicateTitle = await uow.TagGroups
            .AnyAsync(x => x.Title == request.Title && x.Id != request.Id, ct);

        if (duplicateTitle)
            return Result.Failed("این عنوان گروه تگ قبلاً ثبت شده است");

        tagGroup.Title = request.Title;
        tagGroup.Color = request.Color;
        tagGroup.Priority = request.Priority;
        tagGroup.TagGroupType = request.TagGroupType;

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
