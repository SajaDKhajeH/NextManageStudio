namespace Studio.Application.Features.Tenants.Commands.UpdateTenant;

/// <summary>Edits a tenant's profile and active state. The API key is never changed here.</summary>
public record UpdateTenantCommand(
    int Id,
    string FullName,
    string Mobile,
    string DomainName,
    string BusinessName,
    string WebsiteUrl,
    string Tel,
    string Address,
    string PostalCode,
    string State,
    string City,
    bool IsActive
    ) : IRequest<Result<int>>;
