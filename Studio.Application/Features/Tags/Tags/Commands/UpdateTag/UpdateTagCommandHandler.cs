namespace Studio.Application.Features.Tags.Tags.Commands.UpdateTag;

public class UpdateTagCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UpdateTagCommand, Result>
{
    public async Task<Result> Handle(UpdateTagCommand request, CancellationToken ct)
    {
        var tag = await uow.Tags
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (tag is null)
            return Result.Failed("تگ یافت نشد");

        var groupExists = await uow.TagGroups
            .AnyAsync(x => x.Id == request.GroupId, ct);

        if (!groupExists)
            return Result.Failed("گروه تگ یافت نشد");

        var duplicateTitle = await uow.Tags
            .AnyAsync(x => x.Title == request.Title && x.GroupId == request.GroupId && x.Id != request.Id, ct);

        if (duplicateTitle)
            return Result.Failed("این عنوان تگ در این گروه قبلاً ثبت شده است");

        tag.Title = request.Title;
        tag.Priority = request.Priority;
        tag.GroupId = request.GroupId;

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
