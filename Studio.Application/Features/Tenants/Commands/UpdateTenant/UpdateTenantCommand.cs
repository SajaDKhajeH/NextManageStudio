namespace Studio.Application.Features.Tenants.Commands.UpdateTenant;

/// <summary>Edits a tenant's profile and active state. The API key is never changed here.</summary>
/// <param name="BookingUrl"><c>null</c> leaves it as it is (a form that does not know the field yet); empty or <c>-</c> removes it.</param>
/// <param name="BirthDate">Jalali <c>yyyy/MM/dd</c>. <c>null</c> leaves it as it is; empty removes it.</param>
/// <param name="IsToman">Unit of the studio's amounts. <c>null</c> leaves it as it is. Only the unit changes: stored amounts are not converted.</param>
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
    bool IsActive,
    string BookingUrl = null,
    string BirthDate = null,
    bool? IsToman = null
    ) : IRequest<Result<int>>;
