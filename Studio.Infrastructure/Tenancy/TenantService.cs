using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Tenancy;

public class TenantService : ITenantService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    public TenantService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public TenantContext CurrentTenant
    {
        get
        {
            var tenant = new TenantResolver().ResolveTenant(_httpContextAccessor.HttpContext);

            // Fetch tenant information from database

            return FetchTenantFromDatabase(tenant);//my be need to refactor

            //return new TenantContext { TenantId = tenantId, TenantName = "Tenant Name" };
        }
    }
    private TenantContext FetchTenantFromDatabase(string hostName)
    {
        if (hostName.Equals("localhost"))
            return new TenantContext() { TenantId = 1, TenantName = "TestDebug" };
        return new TenantContext();
    }
}
