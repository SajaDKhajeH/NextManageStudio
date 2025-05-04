using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Studio.Infrastructure.Persistence.Interceptors;

public class AuditableEntityInterceptor : SaveChangesInterceptor
{
}