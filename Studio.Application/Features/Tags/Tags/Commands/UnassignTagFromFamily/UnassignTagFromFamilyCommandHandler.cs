namespace Studio.Application.Features.Tags.Tags.Commands.UnassignTagFromFamily;

public class UnassignTagFromFamilyCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UnassignTagFromFamilyCommand, Result>
{
    public async Task<Result> Handle(UnassignTagFromFamilyCommand request, CancellationToken ct)
    {
        var familyTag = await uow.FamilyTags
            .FirstOrDefaultAsync(x => x.FamilyId == request.FamilyId && x.TagId == request.TagId, ct);

        if (familyTag is null)
            return Result.Failed("این تگ به این خانواده اختصاص داده نشده است");

        uow.FamilyTags.Remove(familyTag);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result.Failed(saveResult.Message);

        return Result.Ok();
    }
}
