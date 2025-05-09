namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public class DeleteFamilyCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<DeleteFamilyCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result> Handle(DeleteFamilyCommand request, CancellationToken cancellationToken = default)
    {
        // دریافت خانواده مرتبط با FamilyId
        var family = await _uow.Families.FindAsync(request.FamilyId);
        if (family == null)
        {
            return Result.Failed("Family not found." );
        }

        // حذف خانواده
        _uow.Families.Remove(family);

        // ذخیره تغییرات
        var saveResults = await _uow.SaveChangesAsync(cancellationToken);
        if (!saveResults.Success)
        {
            return Result.Failed(saveResults.Message);
        }

        return Result.Ok();
    }
}