using Studio.Shared.Tenancy;

namespace Studio.Application.Common.Interfaces
{
    public interface ITenantService
    {
        public TenantContext CurrentTenant { get; }
    }
}
