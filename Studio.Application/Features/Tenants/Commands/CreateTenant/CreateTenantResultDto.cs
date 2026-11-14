namespace Studio.Application.Features.Tenants.Commands.CreateTenant;

/// <summary>
/// Result of creating a tenant (SEC-A07). <see cref="AdminPassword"/> is the first Admin's one-time password: it is
/// returned only here, so the SystemAdmin must hand it over; the Admin should change it after the first login.
/// </summary>
public sealed record CreateTenantResultDto(int TenantId, string AdminUserName, string AdminPassword);
