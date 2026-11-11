using Microsoft.EntityFrameworkCore;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;

namespace Studio.UnitTests.Tenancy;

/// <summary>
/// SEC-DB01: notifications (SMS log, OTPs) and customer photo reactions are filtered by the request tenant and soft
/// delete, so e.g. RetrySendNotification can no longer load — and re-send — another tenant's SMS by id.
/// </summary>
public class NotificationTenancyTests
{
    [Fact]
    public void Notification_queries_are_scoped_to_the_request_tenant_and_hide_deleted_rows()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 4);

        // Same shape as RetrySendNotificationCommandHandler.
        var ids = new List<long> { 1, 2, 3 };
        var sql = context.Set<Notification>()
            .Where(x => x.FailedTime != null && ids.Contains(x.Id))
            .ToQueryString();

        Assert.Contains("[TenantId] = @__ef_filter__CurrentTenantId", sql);
        Assert.Contains("[Deleted] = CAST(0 AS bit)", sql);
        Assert.Contains("int = 4;", sql);
    }

    [Fact]
    public void Customer_reactions_are_scoped_to_the_request_tenant_and_hide_deleted_rows()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 9);

        var sql = context.Set<CustomerFileReaction>().Where(x => x.ProjectId == 5).ToQueryString();

        Assert.Contains("[TenantId] = @__ef_filter__CurrentTenantId", sql);
        Assert.Contains("[Deleted] = CAST(0 AS bit)", sql);
        Assert.Contains("int = 9;", sql);
    }
}
