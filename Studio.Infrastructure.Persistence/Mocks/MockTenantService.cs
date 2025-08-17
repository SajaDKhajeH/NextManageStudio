using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Persistence.Mocks;

public class MockTenantService : ICurrentTenantService
{
    TenantContext ICurrentTenantService.CurrentTenant => new TenantContext()
    {
        TenantId = 1,
        TenantName = "SysAdmin"
    };
}
