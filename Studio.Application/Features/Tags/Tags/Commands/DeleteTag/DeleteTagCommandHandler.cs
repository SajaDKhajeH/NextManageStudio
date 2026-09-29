namespace Studio.Application.Features.Tags.Tags.Commands.DeleteTag;

public class DeleteTagCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteTagCommand, Result>
{
    public async Task<Result> Handle(DeleteTagCommand request, CancellationToken ct)
    {
        var tag = await uow.Tags
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (tag is null)
            return Result.Failed("تگ یافت نشد");

        var usedInFamily = await uow.FamilyTags
            .AnyAsync(x => x.TagId == request.Id, ct);

        if (usedInFamily)
            return Result.Failed("امکان حذف این تگ وجود ندارد زیرا به خانواده اختصاص داده شده است");

        var usedInProject = await uow.ProjectTags
            .AnyAsync(x => x.TagId == request.Id, ct);

        if (usedInProject)
            return Result.Failed("امکان حذف این تگ وجود ندارد زیرا به پروژه اختصاص داده شده است");

        uow.Tags.Remove(tag);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
