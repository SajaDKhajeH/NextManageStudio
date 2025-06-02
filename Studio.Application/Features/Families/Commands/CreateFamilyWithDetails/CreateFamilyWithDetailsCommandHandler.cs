using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommandHandler(IStudioUnitOfWork uow)
 : IRequestHandler<CreateFamilyWithDetailsCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateFamilyWithDetailsCommand request, CancellationToken cancellationToken = default)
    {
        using var transaction = await uow.BeginTransactionAsync();

        try
        {
            Guid? fatherId = null;
            if (request.Father.HasData())
            {
                if (!string.IsNullOrEmpty(request.Father.Mobile))
                {
                    var isDuplicateFatherMobile = await uow.Persons
                        .Where(x => x.Mobile == request.Father.Mobile)
                        .AnyAsync();

                    if (isDuplicateFatherMobile)
                    {
                        await transaction.RollbackAsync();
                        return Result<Guid>.Failed("شماره موبایل پدر قبلا در سیستم ذخیره شده!");
                    }
                }
                var fatherBirthDate = new PersianDate(request.Father.BirthDate);
                fatherId = Guid.NewGuid();
                var father = new Person
                {
                    Id = fatherId.Value,
                    FirstName = request.Father.FirstName,
                    LastName = request.Father.LastName,
                    Mobile = request.Father.Mobile,
                    BirthDate = fatherBirthDate.Date,
                    BirthDateMiladi = fatherBirthDate.MiladiDate,
                    Gender = request.Father.Gender,
                };
                uow.Persons.Add(father);
            }

            Guid? motherId = null;
            if (request.Mother.HasData())
            {
                if (!string.IsNullOrEmpty(request.Mother.Mobile))
                {
                    var isDuplicateMotherMobile = await uow.Persons
                        .Where(x => x.Mobile == request.Mother.Mobile)
                        .AnyAsync();

                    if (isDuplicateMotherMobile)
                    {
                        await transaction.RollbackAsync();
                        return Result<Guid>.Failed("شماره موبایل مادر قبلا در سیستم ذخیره شده!");
                    }
                }
                var motherBirthDate = new PersianDate(request.Mother.BirthDate);
                motherId = Guid.NewGuid();
                var mother = new Person
                {
                    Id = motherId.Value,
                    FirstName = request.Mother.FirstName,
                    LastName = request.Mother.LastName,
                    Mobile = request.Mother.Mobile,
                    BirthDate = motherBirthDate.Date,
                    BirthDateMiladi = motherBirthDate.MiladiDate,
                    Gender = request.Mother.Gender,
                };
                uow.Persons.Add(mother);
            }

            var marriageDate = new PersianDate(request.MarriageDate);
            var family = new Family
            {
                Id = Guid.NewGuid(),
                Title = request.Title,
                FatherId = fatherId,
                MotherId = motherId,
                Description = request.Desc,
                DiscoveryMethodId = request.DiscoveryMethodId,
                MarriageDate = marriageDate.Date,
                MarriageDateMiladi = marriageDate.MiladiDate,
                Tel = request.Phone,
                Address = request.Address,
                Active = request.Active
            };
            uow.Families.Add(family);

            if (request.Children != null)
            {
                foreach (var childDto in request.Children)
                {
                    var childBirthDate = new PersianDate(childDto.BirthDate);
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
                    uow.Children.Add(child);
                }
            }

            //TODO::
            //EXEC[dbo].[usp_SendSMS_WhenAddFamily] @RersultId=>(FamilyId)

            var saveResult = await uow.SaveChangesAsync(cancellationToken);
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