using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>PERSIST-05, opt-in, rolled back: a duplicate business key is rejected by the database as a Conflict.</summary>
public class UniqueBusinessKeyIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Duplicate_setting_key_is_a_conflict_not_a_500()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        const int tenantId = 2;

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, new Tenant(tenantId));
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        var existing = await db.Set<Setting>().AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId);
        if (existing == null) return;

        await using var tx = await uow.BeginTransactionAsync(default);
        db.Set<Setting>().Add(new Setting { TenantId = tenantId, Key = existing.Key, Value = "duplicate" });
        var result = await uow.SaveChangesAsync(default);
        await tx.RollbackAsync();

        Assert.False(result.Success);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }
}
