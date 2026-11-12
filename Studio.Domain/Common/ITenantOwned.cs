namespace Studio.Domain.Common;

/// <summary>
/// Marks a tenant-owned entity (DOM-01). Every implementation must have a tenant query filter
/// (<c>StudioDbContext.QueryFilters.cs</c>, enforced by a unit test) and is protected on write by
/// <c>TenantIntegrityInterceptor</c> (stamped on insert, cross-tenant changes rejected).
/// <see cref="BaseTenantEntity"/> implements it; entities without creation info (e.g. rows written by anonymous
/// requests, which have no user for <c>CreatedById</c>) implement it directly.
/// </summary>
public interface ITenantOwned
{
    int TenantId { get; set; }
}
