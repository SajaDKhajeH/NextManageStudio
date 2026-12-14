namespace Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;

/// <summary>A platform admin sets a new password for a staff account of any tenant.</summary>
public record SetTenantUserPasswordCommand(int TenantId, long UserId, string Password) : IRequest<Result>;
