using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.UnitTests.Tenancy;
using System.Diagnostics;

namespace Studio.UnitTests.Integration;

/// <summary>
/// CRIT-06: verifies <c>AcquireExclusiveLockAsync</c> against a real SQL Server. Opt-in: runs only when the
/// <c>STUDIO_INTEGRATION_DB</c> environment variable holds a connection string. Writes no data (transactions roll back).
/// </summary>
public class BookingLockIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private static StudioUnitOfWork CreateUnitOfWork(out StudioDbContext context)
    {
        var options = new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options;
        context = new StudioDbContext(options, TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        return new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);
    }

    [Fact]
    public async Task Second_transaction_waits_until_the_first_releases_the_lock()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var resource = $"test-booking-lock:{Guid.NewGuid():N}";
        await using var first = CreateUnitOfWork(out _);
        await using var second = CreateUnitOfWork(out _);

        await using var tx1 = await first.BeginTransactionAsync(default);
        await first.AcquireExclusiveLockAsync(resource, default);

        var holdFor = TimeSpan.FromMilliseconds(1500);
        var stopwatch = Stopwatch.StartNew();
        var secondAcquired = Task.Run(async () =>
        {
            await using var tx2 = await second.BeginTransactionAsync(default);
            await second.AcquireExclusiveLockAsync(resource, default);
            var waited = stopwatch.Elapsed;
            await tx2.RollbackAsync();
            return waited;
        });

        await Task.Delay(holdFor);
        Assert.False(secondAcquired.IsCompleted, "second transaction must block while the first holds the lock");
        await tx1.RollbackAsync(); // releases the lock

        var waitedFor = await secondAcquired;
        Assert.True(waitedFor >= holdFor, $"second lock acquired after {waitedFor}, expected ≥ {holdFor}");
    }

    [Fact]
    public async Task Lock_requires_a_transaction()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        await using var uow = CreateUnitOfWork(out _);
        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.AcquireExclusiveLockAsync("x", default));
    }
}
