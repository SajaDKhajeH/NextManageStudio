using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Middlewares
{
    public class TenantValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger _logger;
        private readonly IMemoryCache _memoryCache;
        private readonly IServiceProvider _serviceProvider;
        private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(5);

        public TenantValidationMiddleware(RequestDelegate next, ILogger logger, IMemoryCache memoryCache, IServiceProvider serviceProvider)
        {
            _next = next;
            _logger = logger;
            _memoryCache = memoryCache;
            _serviceProvider = serviceProvider;
        }

        public async Task Invoke(HttpContext context)
        {
            var tenant = new TenantResolver().ResolveTenant(context, _logger);
            if (string.IsNullOrEmpty(tenant))
            {
                if (SkipAuthRole(context.Request.Path))
                {
                    await _next(context);
                    return; // Do not continue to the next middleware
                }

                _logger.Warning("Invalid tenant: {Tenant}", tenant);
                context.Response.StatusCode = StatusCodes.Status403Forbidden; // Better status code
                await context.Response.WriteAsync("Invalid or missing tenant");
                return; // Do not continue to the next middleware
            }

            if (!_memoryCache.TryGetValue(tenant, out TenantContext? tenantContext))
            {
                tenantContext = await FetchTenantFromDatabase(tenant);
                if (tenantContext == null)
                {
                    _logger.Warning("Tenant not found: {Tenant}", tenant);
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsync("Tenant not found or inactive");
                    return;
                }

                _memoryCache.Set(tenant, tenantContext, _cacheExpiration);
            }

            context.Items["TenantContext"] = tenantContext; // Attach tenant to HttpContext for later use
            await _next(context); // Continue to the next middleware
        }

        private bool SkipAuthRole(PathString path)
        {
            string route = path.HasValue ? path.Value.ToString() : "";
            if (string.IsNullOrEmpty(route))
                return false;

            if (route.Equals("/live"))
                return true;

            if (route.Equals("/health"))
                return true;

            if (route.Contains("swagger"))
                return true;

            return false;
        }

        private async Task<TenantContext?> FetchTenantFromDatabase(string tenant)
        {
            //tenant = "stage.studiomanagement.ir";//TODO:: DEBUG
            using var scope = _serviceProvider.CreateScope();
            var connectionFactory = scope.ServiceProvider.GetRequiredService<ISqlConnectionFactory>();
            var db = connectionFactory.CreateOpenConnectionAsync(default).GetAwaiter().GetResult();

            var sql = "SELECT Id TenantId,BusinessName TenantName FROM base.Tenant WHERE DomainName=@tenant AND Active=1";
            var item = await db.QueryFirstOrDefaultAsync<TenantContext>(sql, new 
            { 
                tenant 
            });



            if (item != null)
            {
                sql = "select [Value] from base.setting where [TenantId] = @TenantId And [key] = 'EnamadId'";
                item.EnamadId = await db.QueryFirstOrDefaultAsync<string>(sql, new
                {
                    item.TenantId
                });
                sql = "select [Value] from base.setting where [TenantId] = @TenantId And [key] = 'EnamadCode'";
                item.EnamadCode = await db.QueryFirstOrDefaultAsync<string>(sql, new
                {
                    item.TenantId
                });
                item.Domain = $"https://{tenant}";
            }

            return item;
        }
    }
}
