using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

public class UpdateFamilyWithDetailsCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<UpdateFamilyWithDetailsCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateFamilyWithDetailsCommand request, CancellationToken ct)
    {
        await using var transaction = await uow.BeginTransactionAsync(ct);

        try
        {
            long? fatherId = null;
            if (request.Father.HasData())
            {
                if (!string.IsNullOrEmpty(request.Father.Mobile))
                {
                    var duplicateFatherMobileId = await uow.Persons
                        .Where(x => x.Mobile == request.Father.Mobile)
                        .Select(x => x.Id)
                        .SingleOrDefaultAsync(ct);

                    if (duplicateFatherMobileId != 0)
                    {
                        if (duplicateFatherMobileId != request.Father.Id)
                        {
                            return Result<long>.Failed("شماره موبایل پدر قبلا در سیستم ذخیره شده!");
                        }
                    }
                }

                Person father = null;
                if (request.Father.Id.HasValue)
                {
                    father = await uow.Persons
                        .Where(x => x.Id == request.Father.Id.Value)
                        .SingleAsync(ct);
                }
                else
                {
                    father = new Person()
                    {
                        Id = 0
                    };
                }

                var fatherBirthDate = new PersianDate(request.Father.BirthDate);
                father.FirstName = request.Father.FirstName;
                father.LastName = request.Father.LastName;
                father.Mobile = request.Father.Mobile;
                father.BirthDate = fatherBirthDate.Date;
                father.BirthDateMiladi = fatherBirthDate.MiladiDate;
                father.Gender = request.Father.Gender;
                if (request.Father.Id.HasValue)
                    uow.Persons.Update(father);
                else
                {
                    uow.Persons.Add(father);
                    var res = await uow.SaveChangesAsync(ct);
                    if (!res.Success)
                    {
                        await transaction.RollbackAsync(ct);
                        return Result<long>.Failed(res.Message);
                    }
                }


                fatherId = father.Id;
            }
            else
            {
                if (request.Father.Id.HasValue)
                {
                    uow.Persons.Remove(uow.Persons.Single(x => x.Id == request.Father.Id));
                    fatherId = null;
                }
            }

            long? motherId = null;
            if (request.Mother.HasData())
            {
                if (!string.IsNullOrEmpty(request.Mother.Mobile))
                {
                    var duplicateMotherMobileId = await uow.Persons
                        .Where(x => x.Mobile == request.Mother.Mobile)
                        .Select(x => x.Id)
                        .SingleOrDefaultAsync(ct);

                    if (duplicateMotherMobileId != 0)
                    {
                        if (duplicateMotherMobileId != request.Mother.Id)
                        {
                            return Result<long>.Failed("شماره موبایل مادر قبلا در سیستم ذخیره شده!");
                        }
                    }
                }

                Person mother = null;
                if (request.Mother.Id.HasValue)
                {
                    mother = await uow.Persons
                        .Where(x => x.Id == request.Mother.Id.Value)
                        .SingleAsync(ct);
                }
                else
                {
                    mother = new Person()
                    {
                        Id = 0
                    };
                }

                var motherBirthDate = new PersianDate(request.Mother.BirthDate);
                mother.FirstName = request.Mother.FirstName;
                mother.LastName = request.Mother.LastName;
                mother.Mobile = request.Mother.Mobile;
                mother.BirthDate = motherBirthDate.Date;
                mother.BirthDateMiladi = motherBirthDate.MiladiDate;
                mother.Gender = request.Mother.Gender;
                if (request.Mother.Id.HasValue)
                {
                    uow.Persons.Update(mother);
                }
                else
                {
                    uow.Persons.Add(mother);
                    var res = await uow.SaveChangesAsync(ct);
                    if (!res.Success)
                    {
                        await transaction.RollbackAsync(ct);
                        return Result<long>.Failed(res.Message);
                    }
                }

                motherId = mother.Id;
            }
            else
            {
                if (request.Mother.Id.HasValue)
                {
                    uow.Persons.Remove(uow.Persons.Single(x => x.Id == request.Mother.Id));
                    motherId = null;
                }
            }


            var marriageDate = new PersianDate(request.MarriageDate);
            var family = await uow.Families
                .Include(x => x.Children)
                .Where(x => x.Id == request.Id)
                .SingleAsync(ct);
            family.Title = request.Title;
            family.Description = request.Desc;
            family.MarriageDate = marriageDate.Date;
            family.MarriageDateMiladi = marriageDate.MiladiDate;
            family.DiscoveryMethodId = request.DiscoveryMethodId;
            family.Tel = request.Phone;
            family.Address = request.Address;
            family.Active = request.Active;
            family.FatherId = fatherId;
            family.MotherId = motherId;
            uow.Families.Update(family);

            var oldChildren = family.Children;
            var deleteChildren = oldChildren.Where(x => !request.Children.Any(y => y.Id == x.Id));
            if (deleteChildren.Any())
                uow.Children.RemoveRange(deleteChildren);

            foreach (var childDto in request.Children)
            {
                var child = oldChildren.Where(x => x.Id == childDto.Id).SingleOrDefault();
                bool update = true;
                if (child == null)
                {
                    child = new Child
                    {
                        Id = 0,
                        FamilyId = family.Id
                    };
                    update = false;
                }

                child.FirstName = childDto.FirstName;
                child.Gender = childDto.Gender;
                var childBirthDate = new PersianDate(childDto.BirthDate);
                child.BirthDate = childBirthDate.Date;
                child.BirthDateMiladi = childBirthDate.MiladiDate;
                child.HospitalId = childDto.HospitalId;
                if (update)
                    uow.Children.Update(child);
                else
                    uow.Children.Add(child);
            }

            var saveResult = await uow.SaveChangesAsync(ct);
            if (!saveResult.Success)
            {
                await transaction.RollbackAsync(ct);
                return Result<long>.Failed(saveResult.Message);
            }

            await transaction.CommitAsync(ct);
            return Result<long>.Ok(family.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            return Result<long>.Failed(ex.Message);
        }
    }
}