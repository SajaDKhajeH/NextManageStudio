using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.AttachScheduleToProject;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.Schedules.Commands.UpdateSchedule;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using ExecutionRolesToStaffRoles = Studio.Infrastructure.Persistence.Migrations.ExecutionRolesToStaffRoles;
using Studio.Infrastructure.Services.Export;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;
using System.Reflection;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The retired execution roles against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied):
/// their data turned into staff roles, the history still readable, and the reservation performer of an appointment on the
/// team of its time. Seeds a throw-away tenant and rolls everything back.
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

    /// <summary>The unit of work of the test, where a handler's own transaction joins the one that is rolled back.</summary>
    public class Joined : DispatchProxy
    {
        private IStudioUnitOfWork _inner = null!;

        public static IStudioUnitOfWork Of(IStudioUnitOfWork inner)
        {
            var proxy = Create<IStudioUnitOfWork, Joined>();
            ((Joined)(object)proxy)._inner = inner;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
            => method!.Name == nameof(IStudioUnitOfWork.BeginTransactionAsync)
                ? Task.FromResult<IDbContextTransaction>(new NoTransaction())
                : method.Invoke(_inner, args);
    }

    private sealed class NoTransaction : IDbContextTransaction
    {
        public Guid TransactionId => Guid.Empty;
        public void Commit() { }
        public Task CommitAsync(CancellationToken ct = default) => Task.CompletedTask;
        public void Rollback() { }
        public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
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
    public async Task Old_data_becomes_staff_roles_and_the_booking_performer_joins_the_team()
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

            var access = new ProjectAccessService(uow, user);
            ExecutionRole OldRole(string? key, string title) => new() { TenantId = tenant.Id, SystemKey = key!, Title = title, Active = true };
            ExecutionRole reservation = OldRole(ExecutionRole.ReservationKey, "رزرواسیون"), reception = OldRole(ExecutionRole.ReceptionKey, "پذیرش"),
                custom = OldRole(null, "چیدمان");
            User sara = new() { FirstName = "سارا", LastName = "تست", UserName = "sara", Password = "x", Active = true },
                omid = new() { FirstName = "امید", LastName = "تست", UserName = "omid", Password = "x", Active = true };
            db.AddRange(reservation, reception, custom, sara, omid);
            await db.SaveChangesAsync();
            // Sara may do reservation and reception; Omid only did a reception once.
            db.AddRange(new ExecutionRoleEligibility { ExecutionRoleId = reservation.Id, UserId = sara.Id },
                new ExecutionRoleEligibility { ExecutionRoleId = reception.Id, UserId = sara.Id },
                new ExecutionRoleEligibility { ExecutionRoleId = custom.Id, UserId = sara.Id });
            await db.SaveChangesAsync();
            Assert.False((await ExecutionCapabilities.BuildAsync(uow, user, ct)).Reservation.Enabled); // not activated yet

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
            ProjectTimeModel Time(long? id, string hour) => new()
            {
                Id = id, Date = Day, Time = hour, Location = new() { Id = location.Id }, Hall = new() { Id = hall.Id },
                StaffsActive = true, Team = [], Equipments = [], Photos = [], Videos = [], Albums = []
            };
            var create = new CreateProjectCommandHandler(uow, new Toman(), new NoEvents(), tenant, access, notifications, user);
            var project = await create.Handle(new()
            {
                ProjectCode = "E-1", ProjectTypeIds = [typeId], FamilyId = family.Id, Description = "",
                ProjectTimes = [Time(null, "10:00"), Time(null, "12:00")]
            }, ct);
            Assert.True(project.Success, project.Message);
            var times = await db.Set<ProjectTime>().AsNoTracking().Where(x => x.ProjectId == project.Data).OrderBy(x => x.Time).ToListAsync();
            ExecutionAssignment Did(ExecutionRole role, User person, ProjectTime at) => new() { ProjectTimeId = at.Id, ExecutionRoleId = role.Id, UserId = person.Id };
            db.AddRange(Did(reservation, sara, times[0]), Did(reception, omid, times[0]), Did(custom, sara, times[0]), Did(reception, sara, times[1]),
                new ExecutionActivity
                {
                    ProjectId = project.Data, ProjectTimeId = times[0].Id, ExecutionRoleId = reception.Id,
                    CompletedAtUtc = DateTime.UtcNow, CompletedDate = ExecutionRules.Day(DateTime.UtcNow), ActorUserId = adminId,
                    Performers = [new() { UserId = omid.Id }],
                    Events = [new() { ActorUserId = adminId, OccurredAtUtc = DateTime.UtcNow, Description = "تأیید" }]
                });
            await db.SaveChangesAsync();
            var queued = await db.Set<NotificationSchedule>().CountAsync();

            async Task<string> Team(long timeId) => string.Join(" ", (await db.Set<ProjectStaff>().AsNoTracking().Where(x => x.ProjectTimeId == timeId)
                    .Select(x => new { x.StaffUserRole.User.UserName, x.StaffUserRole.RoleId, x.Fee.Amount }).ToListAsync())
                .Select(x => $"{(Roles)x.RoleId}:{x.UserName}:{x.Amount:0}").Order(StringComparer.Ordinal));

            for (var run = 0; run < 2; run++) // running it again adds nothing
            {
                await db.Database.ExecuteSqlRawAsync(ExecutionRolesToStaffRoles.Conversion);
                db.ChangeTracker.Clear();
                Assert.Equal("Reception:omid:0 Reservation:sara:0", await Team(times[0].Id));
                Assert.Equal("Reception:sara:0", await Team(times[1].Id));
                var people = await db.Set<UserRole>().AsNoTracking().Where(x => x.UserId == sara.Id || x.UserId == omid.Id)
                    .Select(x => new { x.User.UserName, x.RoleId, x.Active }).ToListAsync();
                Assert.Equal("omid:Reception:False sara:Reception:True sara:Reservation:True",
                    string.Join(" ", people.Select(x => $"{x.UserName}:{(Roles)x.RoleId}:{x.Active}").Order(StringComparer.Ordinal)));
                Assert.Equal(["role.reception", "role.reservation"],
                    await db.Set<TenantFeature>().AsNoTracking().Where(x => x.Key.StartsWith("role.")).Select(x => x.Key).OrderBy(x => x).ToListAsync());
            }
            Assert.Equal(queued, await db.Set<NotificationSchedule>().CountAsync()); // no SMS
            Assert.Equal(4, await db.Set<ExecutionAssignment>().CountAsync()); // nothing dropped

            var capability = await ExecutionCapabilities.BuildAsync(uow, user, ct);
            Assert.False(capability.Enabled);
            Assert.Equal(sara.Id, Assert.Single(capability.Reservation.People).Id);

            // The history stays readable, and its time cannot be removed.
            var grid = (await new GetPerformanceGridQueryHandler(uow, user, access).Handle(new GetPerformanceGridQuery { State = "confirmed" }, ct)).Data;
            var row = Assert.Single(grid.Items);
            var detail = (await new GetPerformanceDetailQueryHandler(uow, user, access).Handle(new(row.Id), ct)).Data;
            Assert.True(detail.Events.Count == 1 && !detail.CanCorrect);
            var file = await new ExportPerformanceQueryHandler(uow, user, access, new ExecutionPerformanceExporter())
                .Handle(new ExportPerformanceQuery { State = "confirmed" }, ct);
            Assert.True(file.Success && file.Data.Length > 0);
            db.ChangeTracker.Clear();
            var update = new UpdateProjectCommandHandler(uow, new Toman(), user, new NoEvents(), access, notifications);
            Assert.False((await update.Handle(new()
            {
                Id = project.Data, ProjectCode = "E-1", ProjectTypeIds = [typeId], FamilyId = family.Id, Description = "",
                ProjectTimes = [Time(times[1].Id, "12:00")]
            }, ct)).Success);

            // The performer of an appointment reaches the time created for it, once.
            var date = new PersianDate(Day);
            var booking = new Schedule
            {
                Date = date.Date, MiladiDate = date.MiladiDate!.Value, Time = TimeSpan.FromHours(15), Duration = 30, Description = "",
                FamilyId = family.Id, HallId = hall.Id, LocationId = location.Id, PhotoTopicId = typeId, ReservationPersonnelId = sara.Id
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
            var bookedTime = await db.Set<ProjectTime>().AsNoTracking().Where(x => x.ScheduleId == booking.Id).Select(x => x.Id).SingleAsync();
            Assert.Equal("Reservation:sara:0", await Team(bookedTime));

            // Editing the appointment without moving it keeps the team and its fees; a new performer replaces the old one.
            var nima = new UserRole { RoleId = (byte)Roles.Reservation, Active = true, User = new() { FirstName = "نیما", LastName = "تست", UserName = "nima", Password = "x", Active = true } };
            var photographer = new UserRole { RoleId = (byte)Roles.Photographer, Active = true, UserId = omid.Id };
            db.AddRange(nima, photographer);
            await db.SaveChangesAsync();
            db.Add(new ProjectStaff { ProjectTimeId = bookedTime, StaffUserRoleId = photographer.Id, Fee = new IranianMoney(700) });
            await db.SaveChangesAsync();
            async Task<Result<long>> Edit(long? performer, string hour = "15:00", bool sendPerformer = true)
            {
                db.ChangeTracker.Clear();
                var command = new UpdateScheduleCommand
                {
                    Id = booking.Id, Date = Day, Time = hour, Duration = 30, FamilyId = family.Id, HallId = hall.Id, PhotoTopicId = typeId,
                    ProjectId = project.Data, Desc = "x"
                };
                if (sendPerformer)
                    command.ReservationPersonnelId = performer;
                return await new UpdateScheduleCommandHandler(tenant, Joined.Of(uow), new ScheduleNotifications(uow)).Handle(command, ct);
            }
            var edited = await Edit(null, sendPerformer: false);
            Assert.True(edited.Success, edited.Message);
            Assert.Equal("Photographer:omid:700 Reservation:sara:0", await Team(bookedTime));
            Assert.False((await Edit(omid.Id)).Success); // no reservation role
            Assert.True((await Edit(nima.UserId)).Success);
            Assert.Equal("Photographer:omid:700 Reservation:nima:0", await Team(bookedTime));
            // Another hour is another shift, but the same person took the booking.
            Assert.True((await Edit(nima.UserId, "16:00")).Success);
            Assert.Equal("Reservation:nima:0", await Team(bookedTime));
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
