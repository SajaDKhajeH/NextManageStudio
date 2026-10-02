using Studio.Domain.Entities.Tags;

namespace Studio.Application.Features.Tags.Tags.Commands.AssignTagToFamily;

public class AssignTagToFamilyCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<AssignTagToFamilyCommand, Result>
{
    public async Task<Result> Handle(AssignTagToFamilyCommand request, CancellationToken ct)
    {
        var familyExists = await uow.Families
            .AnyAsync(x => x.Id == request.FamilyId, ct);

        if (!familyExists)
            return Result.Failed("خانواده یافت نشد");

        var tagExists = await uow.Tags
            .AnyAsync(x => x.Id == request.TagId, ct);

        if (!tagExists)
            return Result.Failed("تگ یافت نشد");

        var alreadyAssigned = await uow.FamilyTags
            .AnyAsync(x => x.FamilyId == request.FamilyId && x.TagId == request.TagId, ct);

        if (alreadyAssigned)
            return Result.Failed("این تگ قبلاً به این خانواده اختصاص داده شده است");

        var familyTag = new FamilyTag
        {
            FamilyId = request.FamilyId,
            TagId = request.TagId
        };

        uow.FamilyTags.Add(familyTag);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
