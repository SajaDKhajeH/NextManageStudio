namespace Studio.Domain.Entities.Permissions;

/// <summary>
/// A page a user-role may open. Tenant-owned (SEC-A04): <see cref="BaseTenantEntity"/> gives it the tenant query filter
/// and <c>TenantIntegrityInterceptor</c> protection (same columns as before — no schema change).
/// </summary>
public class Permission : BaseTenantEntity
{
    public short PageId { get; set; }
    public Page Page { get; set; }
    public long UserRoleId { get; set; }
    public UserRole UserRole { get; set; }
}
