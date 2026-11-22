using FluentValidation;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.SendResetPasswordOTP;

public class SendResetPasswordOTPCommandValidator : AbstractValidator<SendResetPasswordOTPCommand>
{
    public SendResetPasswordOTPCommandValidator()
    {
        RuleFor(x => x.Mobile)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("لطفا شماره موبایل را وارد کنید")
            .Must(m => m.NormalizeMobile() != null)
            .WithMessage("لطفا شماره موبایل معتبر وارد کنید");
    }
}
