using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Tenancy;

public class TenantService(IHttpContextAccessor httpContextAccessor, IServiceProvider serviceProvider, ILogger logger) : ITenantService
{
    public TenantContext CurrentTenant
    {
        get
        {
            var tenant = new TenantResolver().ResolveTenant(httpContextAccessor.HttpContext, logger);
            return FetchTenantFromDatabase(tenant);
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
            }).SingleOrDefault();
        if (item == null)
        {
            logger.Fatal("uow.Tenants.Where(x => x.Active && x.DomainName == tenant) is null");
            throw new Exception("item is null");
        }
        return item;
    }
}
