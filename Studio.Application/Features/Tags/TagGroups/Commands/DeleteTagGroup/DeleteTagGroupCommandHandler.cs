namespace Studio.Application.Features.Tags.TagGroups.Commands.DeleteTagGroup;

public class DeleteTagGroupCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteTagGroupCommand, Result>
{
    public async Task<Result> Handle(DeleteTagGroupCommand request, CancellationToken ct)
    {
        var tagGroup = await uow.TagGroups
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (tagGroup is null)
            return Result.Failed("گروه تگ یافت نشد");

        var tagIds = await uow.Tags
            .Where(x => x.GroupId == request.Id)
            .Select(x => x.Id)
            .ToListAsync(ct);

        if (tagIds.Count > 0)
        {
            var usedInFamily = await uow.FamilyTags
                .AnyAsync(x => tagIds.Contains(x.TagId), ct);

            if (usedInFamily)
                return Result.Failed("امکان حذف این گروه تگ وجود ندارد زیرا تگ‌های آن به خانواده اختصاص داده شده‌اند");

            var usedInProject = await uow.ProjectTags
                .AnyAsync(x => tagIds.Contains(x.TagId), ct);

            if (usedInProject)
                return Result.Failed("امکان حذف این گروه تگ وجود ندارد زیرا تگ‌های آن به پروژه اختصاص داده شده‌اند");
        }

        uow.TagGroups.Remove(tagGroup);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
