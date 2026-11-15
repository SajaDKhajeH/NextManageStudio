using FluentValidation;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.ResetPasswordByOTP;

public class ResetPasswordByOTPCommandValidator : AbstractValidator<ResetPasswordByOTPCommand>
{
    public ResetPasswordByOTPCommandValidator()
    {
        RuleFor(x => x.Mobile)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("لطفا شماره موبایل را وارد کنید")
            .Must(m => m.NormalizeMobile() != null)
            .WithMessage("لطفا شماره موبایل معتبر وارد کنید");

        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("لطفا کد تأیید را وارد کنید");
    }
}
