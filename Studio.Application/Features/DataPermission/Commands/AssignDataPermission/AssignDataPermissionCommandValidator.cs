using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

    public class AssignDataPermissionCommandValidator : AbstractValidator<AssignDataPermissionCommand>
{
    public AssignDataPermissionCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Data)
            .Must(ValidPercent)
            .WithMessage(localizer["FamilyIdRequired"]);

    }

    private bool ValidPercent(List<AssignDataPermissionDto> list)
    {
        if (list.Any(x => (x.DiscountPercent ?? 0) > 100) || list.Any(x => (x.DiscountPercent ?? 0) < 0))
            return false;

        return true;
    }
}