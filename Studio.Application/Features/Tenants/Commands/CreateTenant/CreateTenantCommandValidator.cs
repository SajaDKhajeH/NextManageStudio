using FluentValidation;

namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

public class CreateTenantCommandValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantCommandValidator()
    {
        RuleFor(p => p.FullName).NotEmpty().MaximumLength(110);
        RuleFor(p => p.Mobile).Length(11);
        RuleFor(p => p.DomainName).NotEmpty().MaximumLength(59);
        RuleFor(p => p.WebsiteUrl).MaximumLength(59);
        RuleFor(p => p.BookingUrl).MaximumLength(59);
        RuleFor(p => p.BusinessName).NotEmpty().MaximumLength(110);
        RuleFor(p => p.Tel).MaximumLength(32);
        RuleFor(p => p.Address).MaximumLength(4000);
        RuleFor(p => p.PostalCode).MaximumLength(32);
        RuleFor(p => p.State).MaximumLength(32);
        RuleFor(p => p.City).MaximumLength(32);
        RuleFor(p => p.BirthDate).Must(TenantBirthDate.IsValid).WithMessage(TenantBirthDate.InvalidMessage);

    }
}
