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
}
