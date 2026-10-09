using Dapper;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Attributes;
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
            var endpoint = context.GetEndpoint();
            var allowAnonymousTenant = endpoint?.Metadata.GetMetadata<AllowAnonymousTenantAttribute>() != null;

            if (allowAnonymousTenant)
            {
                await _next(context);
                return;
            }

            var resolvedTenant = new TenantResolver().ResolveTenant(context, _logger);
            if (resolvedTenant == null || string.IsNullOrWhiteSpace(resolvedTenant.Value))
            {
                _logger.Warning("Invalid or missing tenant identifier.");
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Invalid or missing tenant");
                return;
            }

            var cacheKey = $"tenant:{(resolvedTenant.Type == TenantResolveType.ApiKey ? "key" : "domain")}:{resolvedTenant.Value}";

            if (!_memoryCache.TryGetValue(cacheKey, out TenantContext? tenantContext))
            {
                tenantContext = await FetchTenantFromDatabase(resolvedTenant);
                if (tenantContext == null)
                {
                    _logger.Warning("Tenant not found or inactive for {Type}: {Identifier}", resolvedTenant.Type, resolvedTenant.Value);
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsync("Tenant not found or inactive");
                    return;
                }

                _memoryCache.Set(cacheKey, tenantContext, _cacheExpiration);
            }

            context.Items["TenantContext"] = tenantContext; // Attach tenant to HttpContext for later use
            await _next(context); // Continue to the next middleware
        }

        private async Task<TenantContext?> FetchTenantFromDatabase(TenantResolutionResult resolvedTenant)
        {
            //resolvedTenant = new TenantResolutionResult
            //(
            //    TenantResolveType.Domain,
            //    "panel.racoonstudio.art"
            //);//TODO:: DEBUG
            using var scope = _serviceProvider.CreateScope();
            var connectionFactory = scope.ServiceProvider.GetRequiredService<ISqlConnectionFactory>();
            var db = connectionFactory.CreateOpenConnectionAsync(default).GetAwaiter().GetResult();

            var sql = resolvedTenant.Type switch
            {
                TenantResolveType.ApiKey => @"SELECT Id AS TenantId, BusinessName AS TenantName, DomainName AS Domain 
                                              FROM base.Tenant 
                                              WHERE ApiKey = @identifier AND Active = 1",

                _ => @"SELECT Id AS TenantId, BusinessName AS TenantName, DomainName AS Domain 
                       FROM base.Tenant 
                       WHERE DomainName = @identifier AND Active = 1"
            };

            var item = await db.QueryFirstOrDefaultAsync<TenantContext>(sql, new
            {
                identifier = resolvedTenant.Value
            });



            if (item != null)
            {
                const string settingSql = "SELECT [Value] FROM base.setting WHERE [TenantId] = @TenantId AND [key] = @Key";

                item.EnamadId = await db.QueryFirstOrDefaultAsync<string>(settingSql, new { item.TenantId, Key = "EnamadId" });
                item.EnamadCode = await db.QueryFirstOrDefaultAsync<string>(settingSql, new { item.TenantId, Key = "EnamadCode" });

                if (!string.IsNullOrEmpty(item.Domain))
                    item.Domain = $"{item.Protocol}{item.Domain}";
            }

            return item;
        }
    }
}
