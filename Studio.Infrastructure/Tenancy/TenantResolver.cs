using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Serilog;

namespace Studio.Infrastructure.Tenancy;

public class TenantResolver
{
    public string ResolveTenant(HttpContext httpContext, ILogger logger)
    {
        StringValues values;
        httpContext.Request.Headers.TryGetValue("Origin", out values);
        var origin = values.FirstOrDefault();
        origin = "http://front.studiomanagement.ir";
        if (string.IsNullOrEmpty(origin))
        {
            logger.Fatal("origin is empty");
            return "";
        }
        var hostName = new Uri(origin).Host;
        logger.Fatal("host name is {HostName}", hostName);
        return hostName;
    }
}
