using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Studio.Infrastructure.Tenancy;

public class TenantResolver
{
    public string ResolveTenant(HttpContext httpContext)
    {
        StringValues values;
        httpContext.Request.Headers.TryGetValue("Origin", out values);
        var origin = values.FirstOrDefault();
        if (string.IsNullOrEmpty(origin))
            return "";
        return new Uri(origin).Host;
    }
}
