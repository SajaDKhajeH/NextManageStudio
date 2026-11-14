using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Specifications;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Context;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Projects;

/// <summary>APP-102: "rules SMS sent" means an SMS sent with a rules link of the project, not any SMS.</summary>
public class RulesSmsSpecificationTests
{
    [Fact]
    public void Rules_sms_is_tied_to_a_rules_acceptance_link()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);

        var sql = ProjectSpecifications.RulesSmsNotifications(uow, 42).ToQueryString();

        Assert.Contains("[ShortUrlType]", sql);
        Assert.Contains("[TypeEntityId]", sql);
        Assert.Contains("LIKE", sql);          // legacy links: project id only in JsonData
        Assert.Contains("[CreationTime]", sql); // SMS at/after the link
    }

    [Fact]
    public void Project_filter_uses_the_same_rule()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);

        var sql = context.Set<Project>().WhereRulesSmsSent(uow).ToQueryString();

        Assert.Contains("[ShortUrlType]", sql);
    }

    [Fact]
    public void Not_sent_is_the_negation_of_sent()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);

        var sql = context.Set<Project>().WhereRulesSmsNotSent(uow).ToQueryString();

        Assert.Contains("NOT EXISTS", sql);  // APP-103: the filter used the "sent" predicate
        Assert.Contains("[ShortUrlType]", sql);
    }

    /// <summary>Opt-in (STUDIO_INTEGRATION_DB), read-only: sent + not sent = all projects of the tenant.</summary>
    [Fact]
    public async Task Sent_and_not_sent_partition_the_projects()
    {
        var cs = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
        if (string.IsNullOrWhiteSpace(cs))
            return;

        await using var db = new Studio.Infrastructure.Persistence.StudioDbContext(
            new DbContextOptionsBuilder<Studio.Infrastructure.Persistence.StudioDbContext>().UseSqlServer(cs).Options,
            TestStudioDbContext.NoUserService, new FixedTenantForTests(2));
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        var all = await db.Set<Project>().CountAsync();
        var sent = await db.Set<Project>().WhereRulesSmsSent(uow).CountAsync();
        var notSent = await db.Set<Project>().WhereRulesSmsNotSent(uow).CountAsync();

        Assert.Equal(all, sent + notSent);
    }

    private sealed class FixedTenantForTests(int id) : Studio.Application.Common.Interfaces.ICurrentTenantService
    {
        public Studio.Shared.Tenancy.TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }
}
