using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails
{
    public class UpdateFamilyWithDetailsCommandHandler(IStudioUnitOfWork uow)
     : IRequestHandler<UpdateFamilyWithDetailsCommand, Result<Guid>>
    {
        private readonly IStudioUnitOfWork _uow = uow;

        public async Task<Result<Guid>> Handle(UpdateFamilyWithDetailsCommand request, CancellationToken cancellationToken = default)
        {
            using var transaction = await _uow.BeginTransactionAsync();

            try
            {
                if (!string.IsNullOrEmpty(request.Mother?.Mobile))
                {
                    var duplicateMotherMobileId = await _uow.Persons
                        .Where(x => x.Mobile == request.Mother.Mobile)
                        .Select(x => x.Id)
                        .SingleOrDefaultAsync();

                    if (duplicateMotherMobileId != request.Mother.Id)
                    {
                        return Result<Guid>.Failed("Mother's Mobile has already been registered.");
                    }
                }

                // بررسی اعتبار شماره موبایل پدر
                if (!string.IsNullOrEmpty(request.Father.Mobile))
                {
                    var duplicateFatherMobileId = await _uow.Persons
                        .Where(x => x.Mobile == request.Father.Mobile)
                        .Select(x => x.Id)
                        .SingleOrDefaultAsync();

                    if (duplicateFatherMobileId != request.Father.Id)
                    {
                        return Result<Guid>.Failed("Father's Mobile has already been registered.");
                    }
                }
                var fatherBirthDate = new BirthDate(request.Father.BirthDate);
                var father = await _uow.Persons.SingleAsync(x => x.Id == request.Father.Id.Value);
                father.FirstName = request.Father.FirstName;
                father.LastName = request.Father.LastName;
                father.Mobile = request.Father.Mobile;
                father.BirthDate = fatherBirthDate.Date;
                father.BirthDateMiladi = fatherBirthDate.MiladiDate;
                father.Gender = request.Father.Gender;
                _uow.Persons.Update(father);

                var motherBirthDate = new BirthDate(request.Mother.BirthDate);
                var mother = await _uow.Persons.SingleAsync(x => x.Id == request.Mother.Id.Value);
                mother.FirstName = request.Mother.FirstName;
                mother.LastName = request.Mother.LastName;
                mother.Mobile = request.Mother.Mobile;
                mother.BirthDate = motherBirthDate.Date;
                mother.BirthDateMiladi = motherBirthDate.MiladiDate;
                mother.Gender = request.Mother.Gender;
                _uow.Persons.Update(mother);

                var marriageDate = new BirthDate(request.MarriageDate);
                var family = await _uow.Families.Include(x => x.Children).SingleAsync(x => x.Id == request.Id);
                family.Title = request.Title;
                family.Description = request.Desc;
                family.MarriageDate = marriageDate.Date;
                family.MarriageDateMiladi = marriageDate.MiladiDate;
                family.Tel = request.Tel;
                family.Address = request.Address;
                family.Active = request.Active;
                _uow.Families.Update(family);

                var oldChildren = family.Children;
                var deleteChildren = oldChildren.Where(x => !request.Children.Any(y => y.Id == x.Id));
                if (deleteChildren.Any())
                    _uow.Children.RemoveRange(deleteChildren);

                foreach (var childDto in request.Children)
                {
                    var child = oldChildren.Where(x => x.Id == childDto.Id).SingleOrDefault();
                    bool update = true;
                    if (child == null)
                    {
                        child = new Child
                        {
                            Id = Guid.NewGuid(),
                            FamilyId = family.Id
                        };
                        update = false;
                    }

                    child.FirstName = childDto.FirstName;
                    child.Gender = childDto.Gender;
                    var childBirthDate = new BirthDate(childDto.BirthDate);
                    child.BirthDate = childBirthDate.Date;
                    child.BirthDateMiladi = childBirthDate.MiladiDate;
                    child.HospitalId = childDto.HospitalId;
                    if (update)
                        _uow.Children.Update(child);
                    else
                        _uow.Children.Add(child);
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
}
