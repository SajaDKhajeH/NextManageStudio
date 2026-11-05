using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Authentication.Commands.SendCustomerOTP;

public class SendCustomerOTPCommandValidator : AbstractValidator<SendCustomerOTPCommand>
{
    public SendCustomerOTPCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.MobileNumber)
            .Cascade(CascadeMode.Stop) // stop after NotNull/NotEmpty so IsValidMobile never sees null
            .NotNull()
            .NotEmpty()
            .WithMessage("لطفا شماره موبایل را وارد کنید")
            .Must(IsValidMobile)
            .WithMessage("لطفا شماره موبایل معتبر وارد کنید");
    }

    private bool IsValidMobile(string arg)
    {
        if (arg.StartsWith("09"))
        {
            return arg.Length == 11;
        }
        if (arg.StartsWith("9"))
        {
            return arg.Length == 10;
        }
        if (arg.StartsWith("+989"))
        {
            return arg.Length == 13;
        }
        if (arg.StartsWith("00989"))
        {
            return arg.Length == 14;
        }
        return false;
    }
}