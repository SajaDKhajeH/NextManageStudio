using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Users.Commands.CreateUser;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.FirstName)
               .NotEmpty().WithMessage(localizer["FirstNameRequired"])
               .MaximumLength(50).WithMessage(localizer["FirstNameMaxLength"]);
    }
}