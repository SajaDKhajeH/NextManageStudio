namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

public record CreateTenantCommand(
    string FullName,
    string Mobile,
    string DomainName,
    string BusinessName,
    string WebsiteUrl
    ) : IRequest<Result<CreateTenantResultDto>>;
