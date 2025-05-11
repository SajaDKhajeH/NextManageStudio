using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<CreateFamilyWithDetailsCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result<Guid>> Handle(CreateFamilyWithDetailsCommand request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _uow.BeginTransactionAsync();

        try
        {
            // بررسی اعتبار شماره موبایل مادر
            if (!string.IsNullOrEmpty(request.Mother?.Mobile))
            {
                var isMotherMobileExists = await _uow.Families.AnyAsync(
                    //f =>
                //f.Mother.Mobile == request.Mother.Mobile
                );

                if (isMotherMobileExists)
                {
                    return Result<Guid>.Failed("Mother's Mobile has already been registered.");
                }
            }

            // بررسی اعتبار شماره موبایل پدر
            if (!string.IsNullOrEmpty(request.Father.Mobile))
            {
                var isFatherMobileExists = await _uow.Families.AnyAsync(
                    //f =>
                //f.Father.Mobile == request.Father.Mobile 
                );

                if (isFatherMobileExists)
                {
                    return Result<Guid>.Failed("Father's Mobile has already been registered.");
                }
            }
            var fatherBirthDate = new BirthDate(request.MarriageDate);
            var father = new Person
            {
                Id = Guid.NewGuid(),
                FirstName = request.Father.FirstName,
                LastName = request.Father.LastName,
                Mobile = request.Father.Mobile,
                BirthDate = fatherBirthDate.Date,
                BirthDateMiladi = fatherBirthDate.MiladiDate,
                Gender = request.Father.Gender,
            };
            _uow.Persons.Add(father);
            var motherBirthDate = new BirthDate(request.MarriageDate);
            var mother = new Person
            {
                Id = Guid.NewGuid(),
                FirstName = request.Mother.FirstName,
                LastName = request.Mother.LastName,
                Mobile = request.Mother.Mobile,
                BirthDate = motherBirthDate.Date,
                BirthDateMiladi = motherBirthDate.MiladiDate,
                Gender = request.Mother.Gender,
            };
            _uow.Persons.Add(mother);
            var marriageDate = new BirthDate(request.MarriageDate);
            var family = new Family
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                FatherId = father.Id,
                MotherId = mother.Id,
                Desc = request.Desc,
                MarriageDate = marriageDate.Date,
                MarriageDateMiladi = marriageDate.MiladiDate,
                Tel = request.Tel,
                Address = request.Address,
                Active = request.Active
            };
            _uow.Families.Add(family);

            if (request.Children != null)
            {
                foreach (var childDto in request.Children)
                {
                    var childBirthDate = new BirthDate(childDto.BirthDate);
                    var child = new Child
                    {
                        Id = Guid.NewGuid(),
                        FamilyId = family.Id,
                        FirstName = childDto.FirstName,
                        Gender = childDto.Gender,
                        BirthDate = childBirthDate.Date,
                        BirthDateMiladi = childBirthDate.MiladiDate,
                        HospitalId = childDto.HospitalId
                    };
                    _uow.Children.Add(child);
                }
            }

            // ذخیره تغییرات
            var saveResult = await _uow.SaveChangesAsync(cancellationToken);
            if (!saveResult.Success)
            {
                await transaction.RollbackAsync();
                return Result<Guid>.Failed(saveResult.Message);
            }

            await transaction.CommitAsync();
            return Result<Guid>.Ok(family.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<Guid>.Failed(ex.Message);
        }
    }
}