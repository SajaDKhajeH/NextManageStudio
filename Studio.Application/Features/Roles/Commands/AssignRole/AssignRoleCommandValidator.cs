using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Roles.Commands.AssignRole
{
    public class AssignRoleCommandValidator : AbstractValidator<AssignRoleCommand>
    {
        public AssignRoleCommandValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(x => x.Roles)
            .NotNull()
            .NotEmpty()
            .WithMessage(localizer["WelcomeMessage"]) // General validation for null/empty array
            .Must(AllRolesAreValid).WithMessage(localizer["WelcomeMessage"]); // Custom validation for invalid roles
        }
        private bool AllRolesAreValid(string[] roles)
        {
            if (roles == null || roles.Length == 0)
                return false;

            var validRoles = Enum.GetNames(typeof(Domain.Enums.Roles));
            return roles.All(role => validRoles.Contains(role));
        }
    }
}
