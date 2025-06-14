using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Studio.Infrastructure.Persistence
{
    public class TenantModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime)
        {
            if (context is StudioDbContext tenantContext)
            {
                // Include the tenant ID in the cache key.
                return (context.GetType(), tenantContext.CurrentTenantId);
            }

            return context.GetType();
        }
    }

}
