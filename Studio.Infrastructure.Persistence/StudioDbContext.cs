using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace Studio.Infrastructure.Persistence;

public partial class StudioDbContext(DbContextOptions<StudioDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("base");
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }
}