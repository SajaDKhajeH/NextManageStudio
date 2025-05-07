using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Users.Commands.CreateUser;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(u => u.FirstName)
               .NotEmpty().WithMessage(localizer["WelcomeMessage"])
               .MaximumLength(50).WithMessage(localizer["WelcomeMessage"]);

        //RuleFor(u => u.LastName)
        //       .NotEmpty().WithMessage("this field is required")
        //       .MaximumLength(50).WithMessage("last name must be less than 50");
    }
}