using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.Roles.Query.GetAllRoles;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using StaffRolesV2 = Studio.Infrastructure.Persistence.Migrations.StaffRolesV2;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Constants;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Role activation and the supervisor conversion of migration StaffRolesV2, against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class StaffRolesIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Admin : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId => 0;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private static async Task RunAsync(Func<StudioDbContext, StudioUnitOfWork, Admin, Task> test)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped
        var user = new Admin { UserId = 1 };
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            user, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("role test", "09120000000", $"rol-{Guid.NewGuid():N}"[..20] + ".test", "role test", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(created.Data.TenantId);
            user.UserId = (await db.Set<User>().SingleAsync(x => x.UserName == "admin")).Id;
            await test(db, uow, user);
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }

    private static User NewUser(string name) => new() { FirstName = name, LastName = "تست", UserName = name, Password = "x", Active = true };

    private static UserRole NewRole(User user, byte role, bool active = true) => new() { RoleId = role, User = user, Active = active };

    [Fact]
    public Task Supervisors_become_designer_or_editor_with_their_permissions_and_rows() => RunAsync(async (db, _, _) =>
    {
        const byte designSupervisor = 2, editorSupervisor = 9;
        User plain = NewUser("plain"), both = NewUser("both"), revoked = NewUser("revoked");
        var plainOld = NewRole(plain, editorSupervisor);
        var bothOld = NewRole(both, designSupervisor);
        var bothNew = NewRole(both, (byte)Roles.Designer);
        var revokedOld = NewRole(revoked, designSupervisor, active: false);
        db.AddRange(plainOld, bothOld, bothNew, revokedOld);
        await db.SaveChangesAsync();

        Permission Page(UserRole role, Pages page) => new() { UserRoleId = role.Id, PageId = (short)page };
        DataPermission Step(UserRole role, long row, bool view, bool next, decimal? discount = null)
            => new() { UserRoleId = role.Id, Category = DataPermissionCategories.DesignerSteps, RowId = row, CanView = view, CanGoNext = next, DiscountPercent = discount };
        var shift = new StudioWorkShift
        {
            ShiftNumber = 1,
            StudioWorkDay = new StudioWorkDay
            {
                Year = 1405, Month = 1, Day = 1, MiladiDate = new DateOnly(2026, 3, 21),
                Hall = new Item { CategoryId = (short)Categories.Hall, Title = "A", Active = true }
            },
            Staffs = [new() { StaffUserRoleId = bothOld.Id }, new() { StaffUserRoleId = bothNew.Id }, new() { StaffUserRoleId = plainOld.Id }]
        };
        db.AddRange(shift, Page(plainOld, Pages.Personnel), Page(bothOld, Pages.Personnel), Page(bothOld, Pages.CustomerProfile),
            Page(bothNew, Pages.CustomerProfile), Page(revokedOld, Pages.Personnel),
            Step(plainOld, 1, false, true), Step(bothOld, 1, true, true, 10), Step(bothNew, 1, false, false, 5),
            Step(bothOld, 2, false, false), Step(bothNew, 3, true, false));
        await db.SaveChangesAsync();

        // On a project time: both rows of one person, and a supervisor alone.
        var time = new ProjectTime
        {
            Date = "1405/01/01", LocationId = shift.StudioWorkDay.HallId, HallId = shift.StudioWorkDay.HallId, StaffsActive = true,
            Project = new Project
            {
                Title = "p", Code = "S-1", Description = "", StatusId = await db.Set<ProjectStatus>().Select(x => x.Id).FirstAsync(),
                Family = new Family { Title = "خانواده", Active = true, Address = "" }
            },
            Staffs = [new() { StaffUserRoleId = bothOld.Id, Fee = new IranianMoney(300) }, new() { StaffUserRoleId = bothNew.Id, Fee = new IranianMoney(200) },
                new() { StaffUserRoleId = plainOld.Id, Fee = new IranianMoney(50) }]
        };
        db.Add(time);
        await db.SaveChangesAsync();

        for (var run = 0; run < 2; run++) // running it again changes nothing
        {
            await db.Database.ExecuteSqlRawAsync(StaffRolesV2.SupervisorConversion);
            db.ChangeTracker.Clear();

            var roles = await db.Set<UserRole>().Where(x => x.UserId == plain.Id || x.UserId == both.Id || x.UserId == revoked.Id).ToListAsync();
            Assert.Equal(6, roles.Count); // nothing deleted, one per person added for the two without the new role
            Assert.All(roles.Where(x => x.RoleId is designSupervisor or editorSupervisor), x => Assert.False(x.Active));
            var plainNew = roles.Single(x => x.UserId == plain.Id && x.RoleId == (byte)Roles.Editor);
            var revokedNew = roles.Single(x => x.UserId == revoked.Id && x.RoleId == (byte)Roles.Designer);
            Assert.True(plainNew.Active);
            Assert.True(roles.Single(x => x.Id == bothNew.Id).Active);
            Assert.False(revokedNew.Active);

            async Task<string> PagesOf(long id) => string.Join(",", await db.Set<Permission>().Where(x => x.UserRoleId == id).Select(x => x.PageId).OrderBy(x => x).ToListAsync());
            Assert.Equal($"{(short)Pages.Personnel}", await PagesOf(plainNew.Id));
            Assert.Equal($"{(short)Pages.Personnel},{(short)Pages.CustomerProfile}", await PagesOf(bothNew.Id));
            Assert.Equal("", await PagesOf(revokedNew.Id));

            async Task<string> StepsOf(long id) => string.Join(" ", (await db.Set<DataPermission>().Where(x => x.UserRoleId == id).OrderBy(x => x.RowId).ToListAsync())
                .Select(x => $"{x.RowId}:{(x.CanView ? 1 : 0)}{(x.CanGoNext ? 1 : 0)}:{x.DiscountPercent:0}"));
            Assert.Equal("1:01:", await StepsOf(plainNew.Id));
            // The wider of the two wins, and what only the supervisor role hid stays visible to the designer.
            Assert.Equal("1:11:10 3:10:", await StepsOf(bothNew.Id));

            var staff = await db.Set<StudioWorkShiftStaff>().Where(x => x.StudioWorkShiftId == shift.Id).Select(x => x.StaffUserRoleId).ToListAsync();
            Assert.Equal(new[] { bothNew.Id, plainNew.Id }.Order(), staff.Order());

            var team = await db.Set<ProjectStaff>().AsNoTracking().Where(x => x.ProjectTimeId == time.Id).ToListAsync();
            Assert.Equal(new[] { (bothNew.Id, 500m), (plainNew.Id, 50m) }.Order(), team.Select(x => (x.StaffUserRoleId, x.Fee.Amount)).Order());
        }
    });

    [Fact]
    public Task A_role_that_needs_activation_is_given_only_in_a_studio_that_has_it() => RunAsync(async (db, uow, user) =>
    {
        var person = NewUser("person");
        db.Add(NewRole(person, (byte)Roles.Photographer));
        await db.SaveChangesAsync();
        var handler = new AssignRoleCommandHandler(uow, new StaffManagementGuard(uow, user));
        Task<Result> Assign(params Roles[] roles)
        {
            db.ChangeTracker.Clear();
            return handler.Handle(new AssignRoleCommand(person.Id, roles.Select(x => x.ToString()).ToArray()), default);
        }
        async Task<string[]> Listed() => (await new GetAllRolesQueryHandler(uow).Handle(new GetAllRolesQuery(person.Id), default)).Select(x => x.Name).ToArray();

        Assert.DoesNotContain(nameof(Roles.Crane), await Listed());
        Assert.DoesNotContain("DesignSupervisor", await Listed());
        Assert.Equal(ErrorType.Validation, (await Assign(Roles.Photographer, Roles.Crane)).ErrorType);

        var feature = new TenantFeature { Key = TenantFeatureKeys.ForRole(nameof(Roles.Crane)), Enabled = true };
        db.Add(feature);
        await db.SaveChangesAsync();
        Assert.Contains(nameof(Roles.Crane), await Listed());
        Assert.True((await Assign(Roles.Photographer, Roles.Crane)).Success);

        // Taken away again: whoever has it keeps it on the next save, but cannot get it back once it is removed.
        await db.Set<TenantFeature>().ExecuteUpdateAsync(x => x.SetProperty(f => f.Enabled, false));
        Assert.Contains(nameof(Roles.Crane), await Listed());
        Assert.True((await Assign(Roles.Photographer, Roles.Crane)).Success);
        Assert.True((await Assign(Roles.Photographer)).Success);
        Assert.False((await Assign(Roles.Photographer, Roles.Crane)).Success);
    });
}
