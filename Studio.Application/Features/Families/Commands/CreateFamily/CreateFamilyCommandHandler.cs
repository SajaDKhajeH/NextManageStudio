using Studio.Domain.Entities;

namespace Studio.Application.Features.Families.Commands.CreateFamily;

public class CreateFamilyCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<CreateFamilyCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result<Guid>> Handle(CreateFamilyCommand request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _uow.BeginTransactionAsync();

        // بررسی اعتبار شماره موبایل مادر
        if (!string.IsNullOrEmpty(request.MotherMobile) && request.MotherMobile.Length > 10)
        {
            var isMotherMobileExists = await _uow.Families.AnyAsync(f =>
            f.Tel == request.MotherMobile ||
            f.Description.Contains(request.MotherMobile));

            if (isMotherMobileExists)
            {
                return Result<Guid>.Failed("Mother's Mobile has already been registered.");
            }
        }

        // بررسی اعتبار شماره موبایل پدر
        if (!string.IsNullOrEmpty(request.FatherMobile) && request.FatherMobile.Length > 10)
        {
            var isFatherMobileExists = await _uow.Families.AnyAsync(f =>
            f.Tel == request.FatherMobile ||
            f.Description.Contains(request.FatherMobile));

            if (isFatherMobileExists)
            {
                return Result<Guid>.Failed("Father's Mobile has already been registered.");
            }
        }

        // افزودن خانواده
        var family = new Family
        {
            Title = request.Title,
            FatherId = request.FatherId,
            MotherId = request.MotherId,
            Tel = request.Tel,
            Description = request.Desc,
            MarriageDate = request.MarriageDate,
            MarriageDateMiladi = DateTime.Parse(request.MarriageDate),
            CreationTime = DateTime.Now,
            ModifiedTime = DateTime.Now
        };

        _uow.Families.Add(family);

        // افزودن فرزندان مرتبط با خانواده
        foreach (var child in request.Children)
        {
            var newChild = new Child
            {
                FirstName = child.FirstName,
                Gender = child.Gender,
                BirthDate = child.BirthDate,
                BirthDateMiladi = child.BirthDateMiladi,
                HospitalId = child.HospitalId,
                FamilyId = family.Id,
                CreationTime = DateTime.Now,
                ModifiedTime = DateTime.Now
            };

            _uow.Children.Add(newChild);
        }

        var saveResults = await _uow.SaveChangesAsync(cancellationToken);
        if (!saveResults.Success)
        {
            await transaction.RollbackAsync();
            return Result<Guid>.Failed(saveResults.Message);
        }

        await transaction.CommitAsync();
        return Result<Guid>.Ok(family.Id);
    }
}