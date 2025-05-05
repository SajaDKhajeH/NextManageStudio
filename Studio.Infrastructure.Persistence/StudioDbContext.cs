using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Persistence.Interceptors;
using System.Reflection;

namespace Studio.Infrastructure.Persistence;

public partial class StudioDbContext(DbContextOptions<StudioDbContext> options, ICurrentUserService currentUserService)
    : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new SoftDeleteInterceptor(currentUserService));
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}