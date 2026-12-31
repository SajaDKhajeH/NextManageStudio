namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

public record CreateTenantCommand(
    string FullName,
    string Mobile,
    string DomainName,
    string BusinessName,
    string WebsiteUrl,
    string Tel = null,
    string Address = null,
    string PostalCode = null,
    string State = null,
    string City = null,
    string BookingUrl = null,
    string BirthDate = null,
    bool IsToman = true
    ) : IRequest<Result<CreateTenantResultDto>>;
