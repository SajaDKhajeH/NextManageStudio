using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionCommandValidator : AbstractValidator<AssignDataPermissionCommand>
{
    public AssignDataPermissionCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.UserRoleId).GreaterThan(0).WithMessage("نقش کاربر نامعتبر است");
        RuleFor(i => i.Data).NotNull().WithMessage("اطلاعات دسترسی ارسال نشده است");
        RuleForEach(i => i.Data).ChildRules(d => d.RuleFor(x => x.RowId).GreaterThan(0).WithMessage("شناسه ردیف نامعتبر است"));
        RuleFor(i => i.Data)
            .Must(ValidPercent)
            .WithMessage("درصد تخفیف وارد شده نامعتبر است!");

    }

    private bool ValidPercent(List<AssignDataPermissionDto> list)
    {
        if (list == null)
            return true; // reported by NotNull
        if (list.Any(x => (x.DiscountPercent ?? 0) > 100) || list.Any(x => (x.DiscountPercent ?? 0) < 0))
            return false;

        if (list.Any(x => (x.DiscountPercent ?? 0).GetDecimalPlaces() > 2))
            return false;

        return true;
    }
}