using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Studio.Infrastructure.Persistence.Mocks;

namespace Studio.Infrastructure.Persistence;

public class StudioDbContextFactory : IDesignTimeDbContextFactory<StudioDbContext>
{
    public StudioDbContext CreateDbContext(string[] args)
    {
        //TODO::
        string cs = "Server=.;TrustServerCertificate=true;Database=Studio;User ID=sa;Password=1;";
        var optionsBuilder = new DbContextOptionsBuilder<StudioDbContext>();
        optionsBuilder.UseSqlServer(cs);
        optionsBuilder.LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information);

        var mockCurrentUserService = new MockCurrentUserService();
        var mockTenantService = new MockTenantService();

        return new StudioDbContext(optionsBuilder.Options, mockCurrentUserService, mockTenantService);
    }
}
