using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.AttachScheduleToProject;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Export;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Execution team end to end against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied):
/// every query it uses must translate. Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class ExecutionTeamIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const string Day = "1404/02/10";

    private sealed class Admin : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId => 0;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
    }

    private sealed class NoEvents : IDomainEventDispatcher
    {
        public Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class NoLog : IProjectActivityLogger
    {
        public Task LogAsync(long projectId, string message, LogTypes logType, bool isSuccess, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class Toman : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => Task.FromResult((TResponse)(object)"1");
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Assign_confirm_report_and_correct()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Admin();
        var tenant = new Tenant();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            user, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var ct = CancellationToken.None;

        await using var outer = await uow.BeginTransactionAsync(ct);
        try
        {
            user.UserId = 1;
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("exec test", "09120000000", $"exe-{Guid.NewGuid():N}"[..20] + ".test", "exec test", ""), ct);
            Assert.True(created.Success, created.Message);
            tenant.Id = created.Data.TenantId;
            uow.UseTenant(tenant.Id);
            var adminId = (await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenant.Id && x.UserName == "admin")).Id;
            user.UserId = adminId;

            // seeded, inactive
            var access = new ProjectAccessService(uow, user);
            var catalog = (await new GetExecutionRolesQueryHandler(uow).Handle(new(), ct)).Data;
            Assert.Equal(3, catalog.TotalCount);
            Assert.All(catalog.Items, x => Assert.False(x.Active));
            var reservation = catalog.Items[0];
            var reception = catalog.Items[1];

            uow.Settings.Add(new Setting { TenantId = tenant.Id, Key = SettingKeys.ExecutionTeamEnabled, Value = "1" });
            Assert.True((await uow.SaveChangesAsync(ct)).Success);

            var saveRole = new SaveExecutionRoleCommandHandler(uow, tenant);
            foreach (var (role, required) in new[] { (reservation, false), (reception, true) })
            {
                var saved = await saveRole.Handle(new(role.Id, role.Version, role.Title, role.DisplayOrder, true, required, true,
                    false, [], [adminId]), ct);
                Assert.True(saved.Success, saved.Message);
            }
            Assert.False((await saveRole.Handle(new(reception.Id, 1, "کهنه", 2, true, true, true, false, [], []), ct)).Success);

            var eligibility = (await new GetPersonnelEligibilityQueryHandler(uow).Handle(new(adminId), ct)).Data;
            Assert.Equal(2, eligibility.RoleIds.Count);
            var savedEligibility = await new SavePersonnelEligibilityCommandHandler(uow, tenant)
                .Handle(new(adminId, eligibility.RoleIds, eligibility.Version), ct);
            Assert.True(savedEligibility.Success, savedEligibility.Message);

            var statuses = await db.Set<ProjectStatus>().Where(x => x.Active && x.StepKey != ProjectStatuses.FailedFinished)
                .OrderBy(x => x.Priority).ToListAsync();
            var target = statuses[1];
            var mappingsBefore = (await new GetStatusMappingsQueryHandler(uow).Handle(new(target.Id), ct)).Data;
            var mappingSaved = await new SaveStatusMappingsCommandHandler(uow, tenant)
                .Handle(new(target.Id, mappingsBefore.Version, [new StatusMappingDto(reception.Id, true, [])]), ct);
            Assert.True(mappingSaved.Success, mappingSaved.Message);
            Assert.Equal(mappingSaved.Data.Version, (await new GetStatusMappingsQueryHandler(uow).Handle(new(target.Id), ct)).Data.Version);

            var raw = await StudioSettingsStore.LoadRawAsync(uow, tenant.Id, ct);
            var capability = await ExecutionCapabilities.BuildAsync(uow, raw, user, ct);
            Assert.True(capability.Enabled && capability.CanAssign && capability.Reservation.Enabled);
            Assert.NotEmpty(await ExecutionOrder.ItemsAsync(uow, ct));

            Item NewItem(Categories category, string title, long? parentId = null)
                => new() { CategoryId = (short)category, Title = title, Active = true, ParentId = parentId };
            var location = NewItem(Categories.Location, "شعبه");
            db.Add(location);
            await db.SaveChangesAsync();
            var hall = NewItem(Categories.Hall, "A", location.Id);
            var family = new Family { Title = "خانواده", Active = true, Address = "" };
            db.AddRange(hall, family);
            await db.SaveChangesAsync();
            var typeId = await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.ProjectType).Select(x => x.Id).FirstAsync();

            var notifications = new ProjectNotifications(uow);
            ProjectTimeModel Time(long? id, string hour, List<ExecutionAssignmentDto>? assignments) => new()
            {
                Id = id, Date = Day, Time = hour, Location = new() { Id = location.Id }, Hall = new() { Id = hall.Id },
                StaffsActive = true, Team = [], Equipments = [], Photos = [], Videos = [], Albums = [], ExecutionAssignments = assignments!
            };
            List<ExecutionAssignmentDto> Reception() => [new() { RoleId = reception.Id, PersonnelId = adminId }];

            var create = new CreateProjectCommandHandler(uow, new Toman(), new NoEvents(), tenant, access, notifications, user);
            CreateProjectCommand Command(List<ExecutionAssignmentDto> assignments) => new()
            {
                ProjectCode = "E-1", ProjectTypeIds = [typeId], FamilyId = family.Id, Description = "",
                ProjectTimes = [Time(null, "10:00", assignments)]
            };
            db.ChangeTracker.Clear();
            // The handler joins the test's transaction, so the rollback it would do itself is done with a savepoint.
            await outer.CreateSavepointAsync("missing", ct);
            var missing = await create.Handle(Command([]), ct);
            Assert.False(missing.Success);
            await outer.RollbackToSavepointAsync("missing", ct);
            db.ChangeTracker.Clear();
            var project = await create.Handle(Command(Reception()), ct);
            Assert.True(project.Success, project.Message);

            var get = new GetProjectQueryHandler(uow, new SettingRepo(uow, null!), user);
            db.ChangeTracker.Clear();
            var loaded = (await get.Handle(new(project.Data), ct)).Data;
            var time = Assert.Single(loaded.ProjectTimes);
            Assert.Equal((reception.Id, false), (Assert.Single(time.ExecutionAssignments).RoleId, time.ExecutionAssignments[0].Locked));

            var prepare = new PrepareStatusTransitionCommandHandler(uow, tenant, access);
            var prepared = (await prepare.Handle(new(project.Data, target.Id), ct)).Data;
            var slot = Assert.Single(prepared.Slots);
            Assert.True(slot.Required);

            var change = new ChangeProjectStatusCommandHandler(uow, new NoLog(), access, tenant, user);
            db.ChangeTracker.Clear();
            Assert.False((await change.Handle(new(project.Data, target.Id), ct)).Success);
            db.ChangeTracker.Clear();
            var changed = await change.Handle(new(project.Data, target.Id, prepared.TransitionToken,
                [new ActivityConfirmationDto { ProjectTimeId = slot.ProjectTimeId, RoleId = slot.RoleId, ActivityKey = slot.ActivityKey, PersonnelIds = [adminId] }]), ct);
            Assert.True(changed.Success, changed.Message);

            var grid = (await new GetPerformanceGridQueryHandler(uow, user, access).Handle(new GetPerformanceGridQuery(), ct)).Data;
            var row = Assert.Single(grid.Items);
            Assert.Equal(("confirmed", 1, 1), (row.State, grid.Summary.ConfirmedCount, grid.Summary.DistinctProjectCount));
            var detail = (await new GetPerformanceDetailQueryHandler(uow, user, access).Handle(new(row.Id), ct)).Data;
            Assert.Single(detail.Events);
            var correct = new CorrectActivityCommandHandler(uow, user, tenant);
            Assert.False((await correct.Handle(new(row.Id, detail.Version, [adminId], "بدون تغییر"), ct)).Success);
            var file = await new ExportPerformanceQueryHandler(uow, user, access, new ExecutionPerformanceExporter())
                .Handle(new ExportPerformanceQuery { State = "confirmed" }, ct);
            Assert.True(file.Success && file.Data.Length > 0);

            // the confirmed role is locked: clearing keeps it, and its time cannot be removed
            var update = new UpdateProjectCommandHandler(uow, new Toman(), user, new NoEvents(), access, notifications);
            UpdateProjectCommand Edit(params ProjectTimeModel[] times) => new()
            {
                Id = project.Data, ProjectCode = "E-1", ProjectTypeIds = [typeId], FamilyId = family.Id, Description = "",
                ProjectTimes = [.. times]
            };
            db.ChangeTracker.Clear();
            var cleared = await update.Handle(Edit(Time(time.Id, "10:00", [])), ct);
            Assert.True(cleared.Success, cleared.Message);
            db.ChangeTracker.Clear();
            Assert.True(Assert.Single((await get.Handle(new(project.Data), ct)).Data.ProjectTimes[0].ExecutionAssignments).Locked);
            db.ChangeTracker.Clear();
            Assert.False((await update.Handle(Edit(Time(null, "12:00", Reception())), ct)).Success);

            // a time that only has a plan (nothing confirmed) can still be removed
            db.ChangeTracker.Clear();
            var two = await update.Handle(Edit(Time(time.Id, "10:00", Reception()), Time(null, "12:00", Reception())), ct);
            Assert.True(two.Success, two.Message);
            db.ChangeTracker.Clear();
            var one = await update.Handle(Edit(Time(time.Id, "10:00", Reception())), ct);
            Assert.True(one.Success, one.Message);

            // the appointment's reservation performer reaches the time created for it, once
            var date = new PersianDate(Day);
            var booking = new Schedule
            {
                Date = date.Date, MiladiDate = date.MiladiDate!.Value, Time = TimeSpan.FromHours(15), Duration = 30, Description = "",
                FamilyId = family.Id, HallId = hall.Id, PhotoTopicId = typeId, ReservationPersonnelId = adminId
            };
            db.Add(booking);
            await db.SaveChangesAsync();
            var attach = new AttachScheduleToProjectCommandHandler(uow, access, notifications);
            for (var i = 0; i < 2; i++)
            {
                db.ChangeTracker.Clear();
                var attached = await attach.Handle(new(booking.Id, project.Data), ct);
                Assert.True(attached.Success, attached.Message);
            }
            var copied = Assert.Single(await db.Set<Studio.Domain.Entities.Execution.ExecutionAssignment>()
                .AsNoTracking().Where(x => x.SourceScheduleId == booking.Id).ToListAsync());
            Assert.Equal((reservation.Id, adminId), (copied.ExecutionRoleId, copied.UserId));
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
