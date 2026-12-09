using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.AttachScheduleToProject;
using Studio.Application.Features.Projects.Commands.CreateGroupedProjects;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.Projects.Queries.GetAppointmentProjectOptions;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Dashboard project registration from appointments (grouped / attach) against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class DashboardProjectIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const string Day = "1405/09/20";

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

    private static string Json(object value) => JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [Fact]
    public async Task Appointments_are_grouped_into_projects_and_attached_to_them()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Admin();
        var tenant = new Tenant();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            user, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            user.UserId = 1;
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("dash test", "09120000000", $"dsh-{Guid.NewGuid():N}"[..20] + ".test", "dash test", ""), default);
            Assert.True(created.Success, created.Message);
            tenant.Id = created.Data.TenantId;
            uow.UseTenant(tenant.Id);
            user.UserId = (await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenant.Id && x.UserName == "admin")).Id;

            Item NewItem(Categories category, string title, long? parentId = null)
                => new() { CategoryId = (short)category, Title = title, Active = true, ParentId = parentId };
            var location = NewItem(Categories.Location, "شعبه");
            db.Add(location);
            await db.SaveChangesAsync();
            var hallA = NewItem(Categories.Hall, "A", location.Id);
            var hallB = NewItem(Categories.Hall, "B", location.Id);
            Family NewFamily(string title) => new() { Title = title, Active = true, Address = "" };
            var first = NewFamily("اول");
            var second = NewFamily("دوم");
            db.AddRange(hallA, hallB, first, second);
            await db.SaveChangesAsync();
            var types = await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.ProjectType).OrderBy(x => x.Id).Take(2).ToListAsync();

            var date = new PersianDate(Day);
            Schedule Booking(Family family, Item hall, int hour, int type = 0, bool canceled = false) => new()
            {
                Date = date.Date, MiladiDate = date.MiladiDate!.Value, Time = TimeSpan.FromHours(hour), Duration = 30,
                Description = "", FamilyId = family.Id, HallId = hall.Id, PhotoTopicId = types[type].Id, IsCanceled = canceled
            };
            var a1 = Booking(first, hallA, 9);
            var a2 = Booking(first, hallB, 11, type: 1);
            var b1 = Booking(second, hallA, 13);
            var b2 = Booking(second, hallA, 15);
            var later = Booking(first, hallA, 17);
            var free = Booking(second, hallB, 18);
            var canceled = Booking(second, hallB, 19, canceled: true);
            db.AddRange(a1, a2, b1, b2, later, free, canceled);
            await db.SaveChangesAsync();
            var deposit = new Transaction
            {
                FamilyId = first.Id, ScheduleId = a1.Id, BesPrice = 100, PriceUnit = "T", Date = date.Date,
                MiladiDate = date.MiladiDate!.Value, PayRegard = PayRegards.ScheduleDeposit, Description = ""
            };
            db.Add(deposit);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var access = new ProjectAccessService(uow, user);
            var notifications = new ProjectNotifications(uow);
            var group = new CreateGroupedProjectsForDaySchedulesCommandHandler(uow, tenant, new NoEvents(), access, notifications);
            async Task<Studio.Application.Common.Result<GroupedProjectsDto>> Create(long locationId, params ScheduleGroupDto[] groups)
            {
                db.ChangeTracker.Clear();
                return await group.Handle(new(Day, locationId, [.. groups]), default);
            }
            Task<int> ProjectCount() => db.Set<Project>().CountAsync();
            async Task<long?> ProjectOf(Schedule s) => await db.Set<Schedule>().Where(x => x.Id == s.Id).Select(x => x.ProjectId).SingleAsync();

            // one shared project for the first customer and two separate ones for the second, in one request
            var result = await Create(location.Id,
                new ScheduleGroupDto(first.Id, [a1.Id, a2.Id]), new ScheduleGroupDto(second.Id, [b1.Id]), new ScheduleGroupDto(second.Id, [b2.Id]));
            Assert.True(result.Success, result.Message);
            var ids = result.Data.Projects.Select(x => x.ProjectId).ToList();
            Assert.Equal(3, ids.Distinct().Count());
            Assert.Equal([a1.Id, a2.Id], result.Data.Projects[0].ScheduleIds);
            Assert.Contains("\"projects\":[{\"projectId\":", Json(result.Data));
            Assert.Equal((ids[0], ids[0], ids[1], ids[2]),
                (await ProjectOf(a1), await ProjectOf(a2), await ProjectOf(b1), await ProjectOf(b2)));
            var shared = await db.Set<ProjectTime>().Where(x => x.ProjectId == ids[0]).OrderBy(x => x.Time).ToListAsync();
            Assert.Equal([(a1.Id, hallA.Id, location.Id), (a2.Id, hallB.Id, location.Id)],
                shared.Select(x => (x.ScheduleId!.Value, x.HallId, x.LocationId)));
            Assert.Equal(2, await db.Set<ProjectProjectType>().CountAsync(x => x.ProjectId == ids[0]));
            Assert.Equal(ids[0], await db.Set<Transaction>().Where(x => x.Id == deposit.Id).Select(x => x.ProjectId).SingleAsync());

            // repeated, canceled, wrong customer or wrong branch: nothing is created, not even for the valid appointment
            var before = await ProjectCount();
            Assert.False((await Create(location.Id, new ScheduleGroupDto(first.Id, [a1.Id, a2.Id]))).Success);
            Assert.False((await Create(location.Id, new ScheduleGroupDto(second.Id, [free.Id]), new ScheduleGroupDto(second.Id, [canceled.Id]))).Success);
            Assert.False((await Create(location.Id, new ScheduleGroupDto(first.Id, [free.Id]))).Success);
            Assert.False((await Create(location.Id + 1000, new ScheduleGroupDto(second.Id, [free.Id]))).Success);
            Assert.Equal(before, await ProjectCount());
            Assert.Null(await ProjectOf(free));

            // the single-appointment flow: lookup, attach, lookup again
            var lookup = new GetAppointmentProjectOptionsQueryHandler(uow, access);
            var options = (await lookup.Handle(new(later.Id), default)).Data;
            Assert.Equal((later.Id, first.Id, Day, 0L), (options.ScheduleId, options.FamilyId, options.Date, options.LinkedProjectId));
            Assert.Equal(ids[0], Assert.Single(options.Projects).Id);
            Assert.Equal(2, options.Projects[0].Times.Count);
            Assert.Contains("\"linkedProjectId\":0", Json(options));

            var attach = new AttachScheduleToProjectCommandHandler(uow, access, notifications);
            for (var i = 0; i < 2; i++) // the repeat changes nothing
            {
                db.ChangeTracker.Clear();
                var attached = await attach.Handle(new(later.Id, ids[0]), default);
                Assert.True(attached.Success, attached.Message);
            }
            Assert.Equal(3, await db.Set<ProjectTime>().CountAsync(x => x.ProjectId == ids[0]));
            Assert.Equal(ids[0], (await lookup.Handle(new(later.Id), default)).Data.LinkedProjectId);
            db.ChangeTracker.Clear();
            Assert.False((await attach.Handle(new(later.Id, ids[1]), default)).Success); // already linked
            db.ChangeTracker.Clear();
            Assert.False((await attach.Handle(new(free.Id, ids[0]), default)).Success); // another customer's project
            Assert.Null(await ProjectOf(free));
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
