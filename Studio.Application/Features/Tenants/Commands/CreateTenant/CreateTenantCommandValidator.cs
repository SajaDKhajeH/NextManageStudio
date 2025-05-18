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
        RuleFor(p => p.BusinessName).NotEmpty().MaximumLength(110);

    }
}
