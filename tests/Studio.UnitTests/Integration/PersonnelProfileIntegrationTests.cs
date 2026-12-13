using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.PersonnelProfile;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>Runs every personnel-profile query against SQL Server (translation errors only show up there).</summary>
public class PersonnelProfileIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Caller(Roles role, long userId) : ICurrentUserService
    {
        public long UserId => userId;
        public long UserRoleId => 0;
        public Roles Role => role;
        public bool IsStaffTeam => role is Roles.Admin or Roles.Secretary;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }

    [Fact]
    public async Task Sections_show_only_the_persons_work_and_respect_access()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("staff test", "09120000000", $"stf-{Guid.NewGuid():N}"[..20] + ".test", "staff test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);

            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var staff = new User { FirstName = "جواد", LastName = "عکاس", UserName = "staff", Password = "x", Mobile = "09120000002", Active = true, CreatedById = admin.Id };
            Item NewItem(Categories category, string title) => new() { CategoryId = (short)category, Title = title, Active = true, CreatedById = admin.Id };
            var hall = NewItem(Categories.Hall, "سالن آبی");
            var location = NewItem(Categories.Location, "مرکزی");
            var topic = NewItem(Categories.ProjectType, "نوزاد");
            var trackType = NewItem(Categories.TrackType, "فروش");
            var family = new Family { Title = "خانواده رضایی", Active = true, Address = "", CreatedById = admin.Id };
            db.AddRange(staff, hall, location, topic, trackType, family);
            await db.SaveChangesAsync();

            var photographer = new UserRole { UserId = staff.Id, RoleId = (byte)Roles.Photographer, Active = true, TenantId = tenantId, CreatedById = admin.Id };
            var designer = new UserRole { UserId = staff.Id, RoleId = (byte)Roles.Designer, Active = true, TenantId = tenantId, CreatedById = admin.Id };
            db.AddRange(photographer, designer);
            await db.SaveChangesAsync();

            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, AlertTime.Tehran).Date;
            var (today, yesterday, tomorrow) = (now.ToShamsi(), now.AddDays(-1).ToShamsi(), now.AddDays(1).ToShamsi());
            var status = await db.Set<ProjectStatus>().FirstAsync(x => x.StepKey != Studio.Domain.Enums.ProjectStatuses.SuccessFinished
                                                                      && x.StepKey != Studio.Domain.Enums.ProjectStatuses.FailedFinished);

            ProjectTime Time(string date) => new()
            {
                Date = date, Time = TimeSpan.FromHours(10), LocationId = location.Id, HallId = hall.Id, CreatedById = admin.Id,
                TenantId = tenantId, Staffs = new List<ProjectStaff>(), Photos = new List<ProjectPhoto>(),
                Videos = new List<ProjectVideo>(), Albums = new List<ProjectAlbum>()
            };
            var coming = Time(tomorrow);
            coming.StaffsActive = true;
            coming.Staffs.Add(new ProjectStaff { StaffUserRoleId = photographer.Id, CreatedById = admin.Id, TenantId = tenantId });
            var past = Time(yesterday);
            past.PhotosActive = true;
            past.Photos.Add(new ProjectPhoto { DesignerId = staff.Id, DeliveryDate = yesterday, CreatedById = admin.Id, TenantId = tenantId });
            db.Add(new Project
            {
                Code = "p1", Title = "p1", Description = "", FamilyId = family.Id, StatusId = status.Id, CreatedById = admin.Id,
                CreationTime = DateTime.Now, ProjectTimes = new List<ProjectTime> { coming, past }
            });

            db.Add(new StudioWorkDay
            {
                TenantId = tenantId, HallId = hall.Id, Year = int.Parse(today[..4]), Month = byte.Parse(today[5..7]),
                Day = byte.Parse(today[8..]), MiladiDate = DateOnly.FromDateTime(now), CreatedById = admin.Id,
                Shifts = new List<StudioWorkShift>
                {
                    new()
                    {
                        TenantId = tenantId, ShiftNumber = 1, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(14),
                        Staffs = new List<StudioWorkShiftStaff> { new() { TenantId = tenantId, StaffUserRoleId = photographer.Id } }
                    }
                }
            });

            // One case the person owns and is late on, and one they worked on that somebody else owns now.
            Track NewTrack() => new() { TenantId = tenantId, FamilyId = family.Id, TypeId = trackType.Id, CreatedById = admin.Id, CreationTime = DateTime.Now };
            TrackDetail Entry(long trackId, long by, long nextBy, int daysAgo) => new()
            {
                TenantId = tenantId, TrackId = trackId, CreatedById = by, Desc = "تماس", Date = now.AddDays(-daysAgo).ToShamsi(),
                MiladiDate = now.AddDays(-daysAgo), Time = "10:00", NextDate = yesterday, NextMiladiDate = now.AddDays(-1),
                NextTime = "10:00", NextTrackById = nextBy
            };
            var owned = NewTrack();
            var passedOn = NewTrack();
            db.AddRange(owned, passedOn);
            await db.SaveChangesAsync();
            db.AddRange(Entry(owned.Id, staff.Id, staff.Id, 3), Entry(passedOn.Id, staff.Id, staff.Id, 5),
                Entry(passedOn.Id, admin.Id, admin.Id, 2));
            db.Add(new Schedule
            {
                TenantId = tenantId, CreatedById = staff.Id, CreationTime = DateTime.Now, SchedulerId = staff.Id, FamilyId = family.Id,
                Date = tomorrow, MiladiDate = now.AddDays(1), Time = TimeSpan.FromHours(10), EndTime = TimeSpan.FromHours(11),
                Duration = 60, PhotoTopicId = topic.Id, Description = ""
            });
            db.Add(new ProjectLog
            {
                ProjectId = coming.ProjectId, Text = "متن محرمانه", IsSuccess = true, LogType = LogTypes.EditProject,
                CreatedById = staff.Id, CreationTime = DateTime.Now, TenantId = tenantId
            });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            (GetPersonnelProfileQueryHandler Header, GetPersonnelProfileSectionQueryHandler Section) As(Roles role, long userId)
            {
                var user = new Caller(role, userId);
                var access = new PersonnelProfileAccess(uow, user);
                var alerts = new AlertAccess(uow, user);
                return (new GetPersonnelProfileQueryHandler(user, access, alerts),
                    new GetPersonnelProfileSectionQueryHandler(uow, user, access, alerts, new PersonnelProfileReader(db),
                        new CustomerProfileReader(db)));
            }

            async Task<T> Load<T>(Roles role, long userId, string section, string? targetId = null, string? roleId = null, string? q = null)
            {
                var result = await As(role, userId).Section.Handle(
                    new() { Id = targetId!, Section = section, RoleId = roleId!, Q = q! }, default);
                Assert.True(result.Success, $"{section}: {result.Message}");
                return Assert.IsType<T>(result.Data);
            }

            // Every granted section runs for a manager, and for the person with a designer or a photographer token.
            foreach (var (role, userId, target) in new[]
                     {
                         (Roles.Admin, admin.Id, staff.Id.ToString()), (Roles.Designer, staff.Id, null),
                         (Roles.Photographer, staff.Id, (string?)null)
                     })
            {
                var header = await As(role, userId).Header.Handle(new(target!), default);
                Assert.True(header.Success, header.Message);
                Assert.Equal(staff.Id.ToString(), header.Data.PersonnelId);
                Assert.Equal(target == null ? "self" : "manager", header.Data.Viewer);
                foreach (var section in header.Data.Sections.Where(s => s.Value).Select(s => s.Key))
                {
                    var result = await As(role, userId).Section.Handle(
                        new() { Id = target!, Section = section, Q = "رضایی", From = yesterday, To = tomorrow }, default);
                    Assert.True(result.Success, $"{role} {section}: {result.Message}");
                }
            }

            var id = staff.Id.ToString();
            var tasks = await Load<PersonnelList>(Roles.Admin, admin.Id, "tasks", id);
            // The late case, the late photo item and tomorrow's time; the case passed on to the admin is not the person's task.
            Assert.Equal(3, tasks.TotalCount);
            Assert.Equal(2, tasks.Items.Count(x => x.Status == "overdue"));
            var photographerOnly = await Load<PersonnelList>(Roles.Admin, admin.Id, "tasks", id, $"legacy_{photographer.Id}");
            Assert.StartsWith("time-", Assert.Single(photographerOnly.Items).Id);

            Assert.Equal(2, (await Load<PersonnelList>(Roles.Admin, admin.Id, "projects", id)).TotalCount);
            Assert.Equal(1, (await Load<PersonnelList>(Roles.Admin, admin.Id, "production", id)).TotalCount);
            Assert.Equal(1, (await Load<PersonnelList>(Roles.Admin, admin.Id, "shifts", id)).TotalCount);
            var followups = await Load<PersonnelList>(Roles.Admin, admin.Id, "followups", id);
            Assert.Equal(new[] { "overdue", "open" }, followups.Items.Select(x => x.Status));
            Assert.Single((await Load<PersonnelOverview>(Roles.Admin, admin.Id, "overview", id)).TodayShifts);

            var timeline = await Load<PersonnelList>(Roles.Admin, admin.Id, "timeline", id);
            Assert.Equal(4, timeline.TotalCount); // log, two follow-up entries, booking
            Assert.Contains(timeline.Items, x => x.Detail == "متن محرمانه");

            // A photographer: no follow-up cases, no log texts, no project links.
            var own = await Load<PersonnelList>(Roles.Photographer, staff.Id, "timeline");
            Assert.DoesNotContain(own.Items, x => x.Detail == "متن محرمانه" || x.Source != null || x.Id.StartsWith("track-"));
            Assert.DoesNotContain((await Load<PersonnelList>(Roles.Photographer, staff.Id, "tasks")).Items, x => x.Id.StartsWith("track-") || x.Source != null);
            var forbidden = await As(Roles.Photographer, staff.Id).Section.Handle(new() { Section = "followups" }, default);
            Assert.Equal(ErrorType.Forbidden, forbidden.ErrorType);

            // Somebody else's profile: only managers, and a secretary never an Admin's.
            Assert.Equal(ErrorType.Forbidden, (await As(Roles.Photographer, staff.Id).Header.Handle(new(admin.Id.ToString()), default)).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await As(Roles.Secretary, staff.Id).Header.Handle(new(admin.Id.ToString()), default)).ErrorType);
            Assert.Equal(ErrorType.NotFound, (await As(Roles.Admin, admin.Id).Header.Handle(new("abc"), default)).ErrorType);
            Assert.Equal(ErrorType.NotFound, (await As(Roles.Admin, admin.Id).Header.Handle(new("999999999"), default)).ErrorType);
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
