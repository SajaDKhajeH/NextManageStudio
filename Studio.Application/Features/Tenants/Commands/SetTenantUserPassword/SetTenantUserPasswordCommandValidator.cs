using FluentValidation;

namespace Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;

public class SetTenantUserPasswordCommandValidator : AbstractValidator<SetTenantUserPasswordCommand>
{
    public const int MinLength = 6;
    public const int MaxLength = 64;

    public SetTenantUserPasswordCommandValidator()
    {
        RuleFor(x => x.TenantId).GreaterThan(0);
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("رمز عبور جدید را وارد کنید")
            .Length(MinLength, MaxLength).WithMessage($"رمز عبور باید بین {MinLength} تا {MaxLength} نویسه باشد");
    }
}
