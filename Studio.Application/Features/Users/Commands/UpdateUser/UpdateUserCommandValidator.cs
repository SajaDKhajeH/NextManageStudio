using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.FirstName)
               .NotEmpty().WithMessage(localizer["FirstNameRequired"])
               .MaximumLength(50).WithMessage(localizer["FirstNameMaxLength"]);
    }
}
