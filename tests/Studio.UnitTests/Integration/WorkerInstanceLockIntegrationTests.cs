using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.BackgroundServices;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>INFRA-06, opt-in: a second worker instance cannot take the tick while the first holds it (waits ~15 s).</summary>
public class WorkerInstanceLockIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Second_instance_skips_while_the_first_holds_the_lock()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;

        var services = new ServiceCollection()
            .AddScoped(_ => new StudioDbContext(
                new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
                TestStudioDbContext.NoUserService, new NoTenant()))
            .AddScoped<IStudioUnitOfWork>(sp => new StudioUnitOfWork(sp.GetRequiredService<StudioDbContext>(), NullLogger<StudioUnitOfWork>.Instance))
            .BuildServiceProvider();
        ILogger logger = NullLogger.Instance;
        var name = "test-" + Guid.NewGuid().ToString("N");

        await using (var first = await WorkerInstanceLock.TryAcquireAsync(services, name, logger, default))
        {
            Assert.NotNull(first);
            await using var second = await WorkerInstanceLock.TryAcquireAsync(services, name, logger, default);
            Assert.Null(second);
        }

        await using var afterRelease = await WorkerInstanceLock.TryAcquireAsync(services, name, logger, default);
        Assert.NotNull(afterRelease);
    }

    private sealed class NoTenant : ICurrentTenantService
    {
        public TenantContext CurrentTenant => null!;
    }
}
