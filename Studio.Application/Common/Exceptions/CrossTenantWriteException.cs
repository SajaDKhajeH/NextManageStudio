namespace Studio.Application.Common.Exceptions;

/// <summary>
/// Raised by the persistence layer when a unit of work scoped to one tenant tries to insert, modify or delete data
/// belonging to another tenant (or to move a row between tenants). Always indicates a bug or an attack, never a
/// business condition, so it is not mapped to a <see cref="Result"/>.
/// </summary>
public sealed class CrossTenantWriteException(string entityType, int scopeTenantId, int entityTenantId, string operation)
    : InvalidOperationException(
        $"Cross-tenant {operation} blocked for {entityType}: unit of work tenant {scopeTenantId}, entity tenant {entityTenantId}.")
{
    public string EntityType { get; } = entityType;
    public int ScopeTenantId { get; } = scopeTenantId;
    public int EntityTenantId { get; } = entityTenantId;
    public string Operation { get; } = operation;
}
