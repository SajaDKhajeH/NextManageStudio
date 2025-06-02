using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.FirstName)
               .NotEmpty().WithMessage(localizer["FirstNameRequired"])
               .MaximumLength(59).WithMessage(localizer["FirstNameMaxLength"]);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage(localizer["LastNameRequired"])
            .MaximumLength(59).WithMessage(localizer["LastNameMaxLength"]);

        RuleFor(x => x.Mobile).Must(CheckMobile)
            .WithMessage("لطفا شماره همراه را بدرستی وارد کنید");
    }
    private bool CheckMobile(string mobile)
    {
        if (string.IsNullOrEmpty(mobile))
            return true;
        return mobile.IsValidMobile();
    }
}
