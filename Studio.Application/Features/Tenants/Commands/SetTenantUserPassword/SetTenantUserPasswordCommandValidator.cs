using FluentValidation;
using Studio.Application.Features.Authentication;

namespace Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;

public class SetTenantUserPasswordCommandValidator : AbstractValidator<SetTenantUserPasswordCommand>
{
    public SetTenantUserPasswordCommandValidator()
    {
        RuleFor(x => x.TenantId).GreaterThan(0);
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("رمز عبور جدید را وارد کنید")
            .Length(PasswordPolicy.MinLength, PasswordPolicy.MaxLength)
            .WithMessage($"رمز عبور باید بین {PasswordPolicy.MinLength} تا {PasswordPolicy.MaxLength} نویسه باشد");
    }
}
