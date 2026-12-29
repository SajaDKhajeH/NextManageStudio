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
        => roles != null && roles.All(role => IsCustomName(role) ||
            !int.TryParse(role, out _)
            && Enum.TryParse<Domain.Enums.Roles>(role, ignoreCase: false, out var parsed)
            && Enum.IsDefined(parsed)
            && parsed != Domain.Enums.Roles.Unknown
            && !Domain.Extentions.RoleExtentions.IsRetired(parsed));
    /// <summary>A role the platform admin added; the handler checks that it exists and the studio has it.</summary>
    private static bool IsCustomName(string role)
        => role != null && role.StartsWith(Domain.Extentions.RoleExtentions.CustomNamePrefix, StringComparison.Ordinal)
           && byte.TryParse(role[Domain.Extentions.RoleExtentions.CustomNamePrefix.Length..], out _);
}
