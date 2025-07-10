using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Persistence.Mocks;

public class MockTenantService : ITenantService
{
    TenantContext ITenantService.CurrentTenant => new TenantContext()
    {
        TenantId = 1,
        TenantName = "SysAdmin"
    };
}
