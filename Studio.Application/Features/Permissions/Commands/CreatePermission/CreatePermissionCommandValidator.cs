using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Permissions.Commands.CreatePermission
{
    public class CreatePermissionCommandValidator : AbstractValidator<CreatePermissionCommand>
    {
        public CreatePermissionCommandValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(p => p.UserRoleId)
                .NotEmpty()
                .WithMessage(localizer["UserRoleIdRequired"]);
        }
    }
}
