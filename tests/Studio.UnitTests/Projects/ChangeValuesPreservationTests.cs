using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Projects;

/// <summary>
/// APP-101 / PERSIST-03: updating a project time from a freshly built instance changes only the editable fields; it
/// never clears the schedule link, the parent link, identity, tenant or creation info. No database needed.
/// </summary>
public class ChangeValuesPreservationTests
{
    private static readonly DateTime Created = new(2026, 1, 2, 3, 4, 5);

    [Fact]
    public void Editable_fields_change_but_links_and_audit_survive()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);

        var tracked = new ProjectTime
        {
            Id = 5,
            ProjectId = 3,
            ScheduleId = 9,
            TenantId = 2,
            HallId = 1,
            LocationId = 1,
            Date = "1405/08/20",
            CreatedById = 7,
            CreationTime = Created
        };
        context.Attach(tracked);

        // What ProjectTimeBuilder produces for an edit: no schedule, no audit, no tenant, no parent link.
        var incoming = new ProjectTime { Id = 5, HallId = 2, LocationId = 4, Date = "1405/08/21" };

        uow.ChangeValues(tracked, incoming);

        Assert.Equal(2, tracked.HallId);
        Assert.Equal(4, tracked.LocationId);
        Assert.Equal("1405/08/21", tracked.Date);

        Assert.Equal(9, tracked.ScheduleId);        // was cleared before the fix
        Assert.Equal(3, tracked.ProjectId);
        Assert.Equal(2, tracked.TenantId);
        Assert.Equal(7, tracked.CreatedById);
        Assert.Equal(Created, tracked.CreationTime);

        var entry = context.Entry(tracked);
        Assert.False(entry.Property(x => x.ScheduleId).IsModified);
        Assert.False(entry.Property(x => x.CreatedById).IsModified);
        Assert.True(entry.Property(x => x.HallId).IsModified);
    }

    [Fact]
    public void A_child_keeps_its_parent_link()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);

        var staff = new ProjectStaff { Id = 11, ProjectTimeId = 5, StaffUserRoleId = 3, TenantId = 2, CreatedById = 7, CreationTime = Created };
        context.Attach(staff);

        uow.ChangeValues(staff, new ProjectStaff { Id = 11, StaffUserRoleId = 4 });

        Assert.Equal(4, staff.StaffUserRoleId);
        Assert.Equal(5, staff.ProjectTimeId); // would have been 0 → orphaned
        Assert.Equal(7, staff.CreatedById);
    }

    [Fact]
    public void Saving_the_project_form_keeps_the_done_mark_of_a_work()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var uow = new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);

        IProjectWork[] stored = [new ProjectPhoto { Id = 1, ProjectTimeId = 5 }, new ProjectAlbum { Id = 2, ProjectTimeId = 5 }, new ProjectVideo { Id = 3, ProjectTimeId = 5 }];
        foreach (var work in stored)
        {
            (work.DoneAtUtc, work.DoneById) = (Created, 7);
            context.Attach(work);
        }

        uow.ChangeValues((ProjectPhoto)stored[0], new ProjectPhoto { Id = 1, SelectCount = 40 });
        uow.ChangeValues((ProjectAlbum)stored[1], new ProjectAlbum { Id = 2, PageCount = 20 });
        uow.ChangeValues((ProjectVideo)stored[2], new ProjectVideo { Id = 3, Title = "کلیپ" });

        Assert.Equal(40, ((ProjectPhoto)stored[0]).SelectCount);
        Assert.All(stored, x => Assert.Equal((Created, 7L), (x.DoneAtUtc, x.DoneById)));
    }

    [Fact]
    public async Task Creation_info_is_stamped_on_insert_only()
    {
        using var context = TestStudioDbContext.Create(requestTenant: 2);
        var interceptor = new CreationInfoInterceptor(TestStudioDbContext.NoUserService);

        var modified = new ProjectTime { Id = 5, ProjectId = 3, TenantId = 2, Date = "1405/08/20", CreatedById = 0, CreationTime = Created };
        context.Attach(modified);
        context.Entry(modified).Property(x => x.HallId).IsModified = true;

        var added = new ProjectTime { ProjectId = 3, TenantId = 2, Date = "1405/08/21" };
        context.Add(added);

        await interceptor.SavingChangesAsync(new DbContextEventData(null!, null!, context), default, default);

        Assert.Equal(0, modified.CreatedById);              // a modified row is never re-stamped
        Assert.Equal(Created, modified.CreationTime);
        Assert.NotEqual(0, added.CreatedById);              // inserts are stamped (fallback admin id without a user)
        Assert.NotEqual(default, added.CreationTime);
    }
}
