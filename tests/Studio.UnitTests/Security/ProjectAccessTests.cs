using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Projects;
using Studio.Domain.Entities.Projects;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Security;

/// <summary>SEC-P03/SEC-P04: project-type access, list filter translation.</summary>
public class ProjectAccessTests
{
    [Fact]
    public void No_denied_types_leaves_the_query_untouched()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        var query = context.Set<Project>().AsQueryable();

        Assert.Same(query, query.WhereAccessible([]));
    }

    [Fact]
    public void Denied_types_are_excluded_in_sql()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);

        var sql = context.Set<Project>().WhereAccessible([7, 9]).ToQueryString();

        Assert.Contains("NOT EXISTS", sql);
        Assert.Contains("[ProjectTypeId]", sql);
    }
}
