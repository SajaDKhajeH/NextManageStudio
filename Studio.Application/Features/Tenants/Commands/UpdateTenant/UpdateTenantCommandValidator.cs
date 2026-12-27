using FluentValidation;

namespace Studio.Application.Features.Tenants.Commands.UpdateTenant;

public class UpdateTenantCommandValidator : AbstractValidator<UpdateTenantCommand>
{
    public UpdateTenantCommandValidator()
    {
        RuleFor(p => p.Id).GreaterThan(0);
        RuleFor(p => p.FullName).NotEmpty().MaximumLength(110);
        // The column allows 20: older rows must stay editable.
        RuleFor(p => p.Mobile).NotEmpty().MaximumLength(20);
        RuleFor(p => p.DomainName).NotEmpty().MaximumLength(59);
        RuleFor(p => p.BusinessName).NotEmpty().MaximumLength(110);
        RuleFor(p => p.WebsiteUrl).MaximumLength(59);
        RuleFor(p => p.BookingUrl).MaximumLength(59);
        RuleFor(p => p.Tel).MaximumLength(32);
        RuleFor(p => p.Address).MaximumLength(4000);
        RuleFor(p => p.PostalCode).MaximumLength(32);
        RuleFor(p => p.State).MaximumLength(32);
        RuleFor(p => p.City).MaximumLength(32);
        RuleFor(p => p.BirthDate).Must(TenantBirthDate.IsValid).WithMessage(TenantBirthDate.InvalidMessage);
    }
}
