using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Exceptions;
using Studio.Application.Features.ProjectWorker;
using Studio.Domain.Common;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.Interceptors;

namespace Studio.UnitTests.Tenancy;

/// <summary>SEC-D02: worker checklists are per project and tenant-scoped. Uses ToQueryString / the interceptor — no database.</summary>
public class ProjectCheckListTenancyTests
{
    /// <summary>
    /// Tenant entities that still have no query filter. Each entry is an open TaskList item; remove it when fixed —
    /// adding a new tenant entity without a filter fails this test.
    /// </summary>
    private static readonly string[] KnownUnfilteredTenantEntities =
    [
        "CustomerFileReaction", // SEC-DB01
        "Notification",         // SEC-DB01
    ];

    [Fact]
    public void Checklist_items_are_tenant_entities_with_a_query_filter()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        var entityType = context.Model.FindEntityType(typeof(ProjectCheckListItem))!;

        Assert.True(typeof(BaseTenantEntity).IsAssignableFrom(entityType.ClrType));
        Assert.NotNull(entityType.GetQueryFilter());
    }

    [Fact]
    public void Checklist_lookup_is_keyed_by_project_step_and_request_tenant()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 7);

        var sql = context.Set<ProjectCheckListItem>().ForProjectStep(projectId: 11, stepId: 22).ToQueryString();

        Assert.Contains("[ProjectId]", sql);
        Assert.Contains("[ParentId]", sql);
        Assert.Contains("[TenantId]", sql);
        Assert.Contains("CurrentTenantId", sql);
        Assert.Contains("int = 7;", sql);
    }

    [Fact]
    public void New_checklist_rows_are_stamped_with_the_request_tenant()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 3);
        var item = new ProjectCheckListItem { ProjectId = 1, ItemId = 2, ParentId = 3, Title = "x" };
        context.Add(item);

        TenantIntegrityInterceptor.Enforce(context);

        Assert.Equal(3, item.TenantId);
    }

    [Fact]
    public void Writing_another_tenants_checklist_row_is_rejected()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);
        context.Add(new ProjectCheckListItem { TenantId = 2, ProjectId = 1, ItemId = 2, ParentId = 3, Title = "x" });

        Assert.Throws<CrossTenantWriteException>(() => TenantIntegrityInterceptor.Enforce(context));
    }

    [Fact]
    public void Current_step_follows_the_worker_category()
    {
        var project = new Project { DesignerStepId = 10, EditorStepId = 20, AlbumDesignerStepId = 30 };

        Assert.Equal(10, ProjectStepCheckList.CurrentStepOf(project, CheckListCategories.ProjectDesignerStep));
        Assert.Equal(20, ProjectStepCheckList.CurrentStepOf(project, CheckListCategories.ProjectEditorStep));
        Assert.Equal(30, ProjectStepCheckList.CurrentStepOf(project, CheckListCategories.ProjectAlbumStep));
        Assert.Null(ProjectStepCheckList.CurrentStepOf(project, CheckListCategories.None));
        Assert.Null(ProjectStepCheckList.CurrentStepOf(project, null));
    }

    [Fact]
    public void Every_tenant_entity_has_a_query_filter_except_known_open_items()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 1);

        var unfiltered = context.Model.GetEntityTypes()
            .Where(t => typeof(BaseTenantEntity).IsAssignableFrom(t.ClrType) && t.BaseType == null)
            .Where(t => t.GetQueryFilter() == null)
            .Select(t => t.ClrType.Name)
            .Order()
            .ToList();

        Assert.Equal(KnownUnfilteredTenantEntities.Order(), unfiltered);
    }
}
