using Studio.Domain.Entities.Tags;

namespace Studio.Application.Features.Tags.Tags.Commands.AssignTagToProject;

public class AssignTagToProjectCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<AssignTagToProjectCommand, Result>
{
    public async Task<Result> Handle(AssignTagToProjectCommand request, CancellationToken ct)
    {
        var projectExists = await uow.Projects
            .AnyAsync(x => x.Id == request.ProjectId, ct);

        if (!projectExists)
            return Result.Failed("پروژه یافت نشد");

        var tagExists = await uow.Tags
            .AnyAsync(x => x.Id == request.TagId, ct);

        if (!tagExists)
            return Result.Failed("تگ یافت نشد");

        var alreadyAssigned = await uow.ProjectTags
            .AnyAsync(x => x.ProjectId == request.ProjectId && x.TagId == request.TagId, ct);

        if (alreadyAssigned)
            return Result.Failed("این تگ قبلاً به این پروژه اختصاص داده شده است");

        var projectTag = new ProjectTag
        {
            ProjectId = request.ProjectId,
            TagId = request.TagId
        };

        uow.ProjectTags.Add(projectTag);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
