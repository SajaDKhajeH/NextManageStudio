using Studio.Application.Common;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Families.Commands.UpdateFamily;

public class UpdateFamilyCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<UpdateFamilyCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<Result> Handle(UpdateFamilyCommand request, CancellationToken cancellationToken = default)
    {
        using var transaction = await _uow.BeginTransactionAsync();

        // دریافت خانواده برای به‌روزرسانی
        var family = await _uow.Families.FindAsync(request.FamilyId);
        if (family == null)
        {
            return Result.Failed("Family not found.");
        }

        // بررسی شماره موبایل مادر برای تکراری بودن
        if (!string.IsNullOrEmpty(request.MotherMobile) && request.MotherMobile.Length > 10)
        {
            var isMotherMobileExists = await _uow.Families.AnyAsync(f =>
            f.Id != request.FamilyId &&
            (f.Tel == request.MotherMobile ||
            f.Description.Contains(request.MotherMobile)));

            if (isMotherMobileExists)
            {
                return Result.Failed("Mother's Mobile already exists in another family.");
            }
        }

        // بررسی شماره موبایل پدر برای تکراری بودن
        if (!string.IsNullOrEmpty(request.FatherMobile) && request.FatherMobile.Length > 10)
        {
            var isFatherMobileExists = await _uow.Families.AnyAsync(f =>
            f.Id != request.FamilyId &&
            (f.Tel == request.FatherMobile ||
            f.Description.Contains(request.FatherMobile)));

            if (isFatherMobileExists)
            {
                return Result.Failed("Father's Mobile already exists in another family.");
            }
        }

        // به‌روزرسانی اطلاعات خانواده
        family.Title = request.Title;
        family.FatherId = request.FatherId;
        family.MotherId = request.MotherId;
        family.Tel = request.Tel;
        family.Description = request.Desc;
        family.MarriageDate = request.MarriageDate;
        family.MarriageDateMiladi = DateTime.Parse(request.MarriageDate ?? string.Empty);
        family.ModifiedTime = DateTime.Now;

        _uow.Families.Update(family);

        // به‌روزرسانی فرزندان خانواده
        var existingChildren = _uow.Children.Where(c => c.FamilyId == family.Id);

        foreach (var childRequest in request.Children)
        {
            if (childRequest.ChildId.HasValue) // فرزند موجود به‌روزرسانی شود
            {
                var existingChild = existingChildren.FirstOrDefault(c => c.Id == childRequest.ChildId);
                if (existingChild != null)
                {
                    existingChild.FirstName = childRequest.FirstName;
                    existingChild.Gender = childRequest.Gender;
                    existingChild.BirthDate = childRequest.BirthDate;
                    existingChild.BirthDateMiladi = childRequest.BirthDateMiladi;
                    existingChild.HospitalId = childRequest.HospitalId;
                    existingChild.ModifiedTime = DateTime.Now;

                    _uow.Children.Update(existingChild);
                }
            }
            else // اضافه کردن فرزند جدید
            {
                var newChild = new Child
                {
                    Id = Guid.NewGuid(),
                    FamilyId = family.Id,
                    FirstName = childRequest.FirstName,
                    Gender = childRequest.Gender,
                    BirthDate = childRequest.BirthDate,
                    BirthDateMiladi = childRequest.BirthDateMiladi,
                    HospitalId = childRequest.HospitalId,
                    CreationTime = DateTime.Now,
                    ModifiedTime = DateTime.Now
                };

                _uow.Children.Add(newChild);
            }
        }

        // ذخیره تغییرات
        var saveResults = await _uow.SaveChangesAsync(cancellationToken);
        if (!saveResults.Success)
        {
            await transaction.RollbackAsync();
            return Result.Failed("Failed to update family and children.");
        }

        await transaction.CommitAsync();
        return Result.Ok();
    }
}