using Studio.Shared.Tenancy;

namespace Studio.Application.Common.Interfaces;

public interface ICurrentTenantService
{
    public TenantContext CurrentTenant { get; }
}
