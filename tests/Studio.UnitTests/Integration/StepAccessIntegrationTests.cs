using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;
using Studio.Application.Features.DataPermission.Commands.AssignDataPermission;
using Studio.Application.Features.Users.Queries.UserDataPermissions;
using Studio.Application.Features.Users.StaffManagement;

namespace Studio.UnitTests.Integration;

/// <summary>
/// «مشاهده» is the only tick of a step on the photo, film and album boards, against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Everything is rolled back.
/// </summary>
public class StepAccessIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role { get; set; } = Roles.Admin;
        public bool IsStaffTeam => Role is Roles.Admin or Roles.Secretary;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class Log : IProjectActivityLogger
    {
        public List<(LogTypes Type, bool Ok, string Text)> Rows { get; } = [];
        public Task LogAsync(long projectId, string message, LogTypes logType, bool isSuccess, CancellationToken ct = default)
        {
            Rows.Add((logType, isSuccess, message));
            return Task.CompletedTask;
        }
    }

    /// <summary>The step command asks only for the steps of its board.</summary>
    private sealed class Steps(IStudioUnitOfWork uow, ICurrentUserService user) : ISender
    {
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => (TResponse)(object)await new GetWorkerStepsQueryHandler(uow, user).Handle((GetWorkerStepsQuery)(object)request, ct);
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Who_sees_a_step_moves_cards_from_it()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Current();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("access test", "09120000000", $"acc-{Guid.NewGuid():N}"[..20] + ".test", "access test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);
            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var adminRole = await db.Set<UserRole>().IgnoreQueryFilters().FirstAsync(x => x.UserId == admin.Id);
            User NewUser(string name) => new() { FirstName = name, LastName = "کارمند", UserName = name, Password = "x", Mobile = "09120000001", CreatedById = admin.Id };
            User secretary = NewUser("secretary"), designer = NewUser("designer");
            db.AddRange(secretary, designer);
            foreach (var seeded in await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.DesignerSteps).ToListAsync())
                seeded.Active = false; // only our own steps count
            await db.SaveChangesAsync();
            UserRole secretaryRole = new() { UserId = secretary.Id, RoleId = (byte)Roles.Secretary, CreatedById = admin.Id },
                designerRole = new() { UserId = designer.Id, RoleId = (byte)Roles.Designer, CreatedById = admin.Id };
            var steps = Enumerable.Range(1, 4).Select(i => new Item
            { CategoryId = (short)Categories.DesignerSteps, Title = "عکس" + i, Active = true, Priority = (short)i, CreatedById = admin.Id }).ToArray();
            var family = new Family { Title = "خانواده", Active = true, Address = "", CreatedById = admin.Id };
            db.AddRange(secretaryRole, designerRole, family);
            db.AddRange(steps);
            await db.SaveChangesAsync();
            var status = await db.Set<ProjectStatus>().OrderBy(x => x.Id).FirstAsync();
            Project NewProject(string code, Item? step) => new()
            { Code = code, Title = "t" + code, Description = "", FamilyId = family.Id, StatusId = status.Id, CreatedById = admin.Id, DesignerStepId = step?.Id };
            Project moved = NewProject("1", steps[1]), untouched = NewProject("2", null), hidden = NewProject("3", steps[2]);
            // Stored before this rule: sees steps 1 and 2 without moving, not step 3; step 4 was added later.
            DataPermission Tick(Item step, bool view) => new()
            { UserRoleId = secretaryRole.Id, Category = DataPermissionCategories.DesignerSteps, RowId = step.Id, CanView = view, CreatedById = admin.Id };
            db.AddRange(moved, untouched, hidden, Tick(steps[0], true), Tick(steps[1], true), Tick(steps[2], false));
            await db.SaveChangesAsync();

            void As(User who, UserRole role)
                => (user.UserId, user.UserRoleId, user.Role) = (who.Id, role.Id, (Roles)role.RoleId);
            var recorder = new ProjectReturnRecorder(new ProjectReturnStore(db), user);
            async Task<Result<ChangeProjectWorkerStepResult>> Move(Project project, Item target)
            {
                db.ChangeTracker.Clear();
                return await new ChangeProjectWorkerStepCommandHandler(uow, user, new Log(), new Steps(uow, user), recorder, new StepSmsStager(uow))
                    .Handle(new() { Id = project.Id, TargetStepId = target.Id, Category = CheckListCategories.ProjectDesignerStep }, default);
            }
            async Task<List<long>> Seen() => (await new GetWorkerStepsQueryHandler(uow, user)
                .Handle(new() { Category = CheckListCategories.ProjectDesignerStep }, default)).Data.Select(x => x.Id).ToList();
            async Task<List<UserDataPermissionsDto>> Window(UserRole role) => (await new UserDataPermissionsQueryHandler(uow)
                .Handle(new() { UserRoleId = role.Id, PermissionCategory = DataPermissionCategories.DesignerSteps }, default)).Data;

            // The window says what the board does, the later step included.
            As(secretary, secretaryRole);
            Assert.Equal([steps[0].Id, steps[1].Id, steps[3].Id], await Seen());
            Assert.Equal([true, true, false, true], (await Window(secretaryRole)).Select(x => x.CanView));

            // Forward and back, over a step she does not see, and out of the step added later.
            Assert.True((await Move(moved, steps[3])).Success);
            Assert.True((await Move(moved, steps[0])).Success);
            // A card nobody has moved yet goes on, one step at a time.
            Assert.False((await Move(untouched, steps[3])).Success);
            Assert.True((await Move(untouched, steps[1])).Success);
            // Neither into nor out of a step she does not see.
            Assert.Equal(ErrorType.Validation, (await Move(moved, steps[2])).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await Move(hidden, steps[0])).ErrorType);

            // Who has no step of the board gets none, and the window shows none.
            As(designer, designerRole);
            Assert.Equal([0L], await Seen());
            Assert.All(await Window(designerRole), x => Assert.False(x.CanView));
            Assert.False((await Move(moved, steps[1])).Success);

            // Saving the window as it is shown changes nobody's board, and one tick is enough for the designer.
            As(admin, adminRole);
            async Task Save(UserRole role, IEnumerable<long> ticked)
            {
                db.ChangeTracker.Clear();
                var rows = await Window(role);
                var saved = await new AssignDataPermissionCommandHandler(uow, new StaffManagementGuard(uow, user)).Handle(new()
                {
                    UserRoleId = role.Id, Category = DataPermissionCategories.DesignerSteps,
                    Data = rows.Select(x => new AssignDataPermissionDto { Id = x.Id, RowId = x.RowId, CanView = ticked.Contains(x.RowId) }).ToList()
                }, default);
                Assert.True(saved.Success, saved.Message);
            }
            await Save(secretaryRole, (await Window(secretaryRole)).Where(x => x.CanView).Select(x => x.RowId));
            await Save(designerRole, [steps[0].Id, steps[1].Id]);
            As(secretary, secretaryRole);
            Assert.Equal([steps[0].Id, steps[1].Id, steps[3].Id], await Seen());
            As(designer, designerRole);
            Assert.Equal([0L, steps[0].Id, steps[1].Id], await Seen());
            Assert.True((await Move(moved, steps[1])).Success);
            Assert.True((await Move(moved, steps[0])).Success);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
