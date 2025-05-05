using Microsoft.AspNetCore.Http;

namespace Studio.Infrastructure.Tenancy;

public class TenantResolver
{
    public string ResolveTenant(HttpContext httpContext)
    {
        return httpContext.Request.Host.Host;
    }
}
