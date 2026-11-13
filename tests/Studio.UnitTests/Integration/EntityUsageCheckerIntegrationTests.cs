using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>APP-403, opt-in, read-only: every FK to Item is checked (here: a project type used by a schedule).</summary>
public class EntityUsageCheckerIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task A_project_type_used_by_a_schedule_is_referenced_and_an_unknown_id_is_not()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, new Tenant(2));
        var checker = new EntityUsageChecker(db);

        var usedTopic = await db.Set<Schedule>().Select(x => (long?)x.PhotoTopicId).FirstOrDefaultAsync();
        if (usedTopic is { } topicId)
            Assert.True(await checker.IsReferencedAsync<Item>(topicId, [], default));

        Assert.False(await checker.IsReferencedAsync<Item>(-1, [], default));
    }

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }
}
