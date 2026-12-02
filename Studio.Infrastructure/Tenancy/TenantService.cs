using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Tenancy;

public class TenantService(IHttpContextAccessor httpContextAccessor) : ICurrentTenantService
{
    public TenantContext? CurrentTenant => httpContextAccessor.HttpContext?.Items[Middlewares.TenantValidationMiddleware.TenantContextItemKey] as TenantContext;
}
