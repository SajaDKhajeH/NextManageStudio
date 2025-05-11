namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public class DeleteFamilyCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<DeleteFamilyCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result> Handle(DeleteFamilyCommand request, CancellationToken cancellationToken = default)
    {
        var family = await _uow.Families.FindAsync(request.FamilyId);
        if (family == null)
        {
            return Result.Failed("Family not found." );
        }

        _uow.Families.Remove(family);

        var saveResults = await _uow.SaveChangesAsync(cancellationToken);
        if (!saveResults.Success)
        {
            return Result.Failed(saveResults.Message);
        }

        return Result.Ok();
    }
}