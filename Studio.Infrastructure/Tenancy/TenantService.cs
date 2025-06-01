using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Tenancy;

public class TenantService(IHttpContextAccessor httpContextAccessor,
    IServiceProvider serviceProvider,
    ILogger logger,
    IMemoryCache memoryCache) : ITenantService
{
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(5);
    public TenantContext CurrentTenant
    {
        get
        {
            var tenant = new TenantResolver().ResolveTenant(httpContextAccessor.HttpContext, logger);

            if (memoryCache.TryGetValue(tenant, out TenantContext cachedTenant))
            {
                return cachedTenant;
            }

            var tenantContext = FetchTenantFromDatabase(tenant);

            if (tenantContext != null)
            {
                memoryCache.Set(tenant, tenantContext, _cacheExpiration);
            }

            return tenantContext;
        }
    }

    private TenantContext FetchTenantFromDatabase(string tenant)
    {
        using var scope = serviceProvider.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
        var item = uow.Tenants.Where(x => x.Active && x.DomainName == tenant)
            .Select(x => new TenantContext
            {
                TenantId = x.Id,
                TenantName = x.BusinessName
            }).Single();
        return item;
    }
}
