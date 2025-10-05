using Studio.Application.Features.Families.Events;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using static Studio.Domain.Enums.NotificationTemplateKeyWords;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommandHandler(IStudioUnitOfWork uow, IDomainEventDispatcher domainEventDispatcher)
 : IRequestHandler<CreateFamilyWithDetailsCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateFamilyWithDetailsCommand request, CancellationToken cancellationToken)
    {
        using var transaction = await uow.BeginTransactionAsync();

        try
        {
            Result saveResult;

            long? fatherId = null;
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
                        return Result<long>.Failed("شماره موبایل پدر قبلا در سیستم ذخیره شده!");
                    }
                }
                var fatherBirthDate = new PersianDate(request.Father.BirthDate);
                fatherId = 0;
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
                saveResult = await uow.SaveChangesAsync(cancellationToken);
                if (saveResult.Success)
                {
                    fatherId = father.Id;
                }
                else
                {
                    await transaction.RollbackAsync();
                    return Result<long>.Failed(saveResult.Message);
                }
            }

            long? motherId = null;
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
                        return Result<long>.Failed("شماره موبایل مادر قبلا در سیستم ذخیره شده!");
                    }
                }
                var motherBirthDate = new PersianDate(request.Mother.BirthDate);
                motherId = 0;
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
                saveResult = await uow.SaveChangesAsync(cancellationToken);
                if (saveResult.Success)
                {
                    motherId = mother.Id;
                }
                else
                {
                    await transaction.RollbackAsync();
                    return Result<long>.Failed(saveResult.Message);
                }
            }

            var marriageDate = new PersianDate(request.MarriageDate);
            var family = new Family
            {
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
            saveResult = await uow.SaveChangesAsync(cancellationToken);
            if (!saveResult.Success)
            {
                await transaction.RollbackAsync();
                return Result<long>.Failed(saveResult.Message);
            }

            if (request.Children != null)
            {
                foreach (var childDto in request.Children)
                {
                    var childBirthDate = new PersianDate(childDto.BirthDate);
                    var child = new Child
                    {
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

            family.AddDomainEvent(new FamilyRegisterEvent
            {
                FamilyTitle = family.Title,
                FatherMobile = request.Father?.Mobile,
                MotherMobile = request.Mother?.Mobile
            });

            saveResult = await uow.SaveChangesAsync(cancellationToken);
            if (!saveResult.Success)
            {
                await transaction.RollbackAsync();
                family.ClearDomainEvents();
                return Result<long>.Failed(saveResult.Message);
            }

            await transaction.CommitAsync();

            await domainEventDispatcher.DispatchEventsAsync(family.DomainEvents);
            family.ClearDomainEvents();

            return Result<long>.Ok(family.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<long>.Failed(ex.Message);
        }
    }
}