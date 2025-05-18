
namespace Studio.Domain.Events;

public class TenantCreatedEvent
{
    public int TenantId { get; }
    public string TenantName { get; }

    public TenantCreatedEvent(int tenantId, string tenantName)
    {
        TenantId = tenantId;
        TenantName = tenantName;
    }
}