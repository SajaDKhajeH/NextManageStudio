using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Roles.Commands.AssignRole;

public class AssignRoleCommandValidator : AbstractValidator<AssignRoleCommand>
{
    public AssignRoleCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.RoleIds)
        .NotNull()
        .NotEmpty()
        .WithMessage("نقشی انتخاب نشده!") // General validation for null/empty array
        .Must(AllRolesAreValid).WithMessage("نقش ها معتبر نیستند!"); // Custom validation for invalid roles
    }
    /// <summary>Every entry must be a defined role name other than Unknown (was: always true — SEC-A03).</summary>
    private bool AllRolesAreValid(string[] roles)
        => roles != null && roles.All(role =>
            !int.TryParse(role, out _)
            && Enum.TryParse<Domain.Enums.Roles>(role, ignoreCase: false, out var parsed)
            && Enum.IsDefined(parsed)
            && parsed != Domain.Enums.Roles.Unknown
            && !Domain.Extentions.RoleExtentions.IsRetired(parsed));
}
