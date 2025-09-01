using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Schedules.Commands.CreateSchedule;

namespace Studio.Application.Features.Authentication.Commands.ChangePassword;
public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Password)
            .NotNull()
            .NotEmpty()
            .WithMessage("لطفا کلمه عبور را وارد کنید");
    }
}
