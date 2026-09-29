namespace Studio.Application.Features.Tags.Tags.Commands.UnassignTagFromProject;

public class UnassignTagFromProjectCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UnassignTagFromProjectCommand, Result>
{
    public async Task<Result> Handle(UnassignTagFromProjectCommand request, CancellationToken ct)
    {
        var projectTag = await uow.ProjectTags
            .FirstOrDefaultAsync(x => x.ProjectId == request.ProjectId && x.TagId == request.TagId, ct);

        if (projectTag is null)
            return Result.Failed("این تگ به این پروژه اختصاص داده نشده است");

        uow.ProjectTags.Remove(projectTag);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
