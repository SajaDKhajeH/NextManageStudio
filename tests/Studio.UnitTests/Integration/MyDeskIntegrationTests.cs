using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.MyDesk;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The desk of a photographer against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied):
/// only their own week and follow-ups. Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class MyDeskIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService, ICurrentTenantService
    {
        public long UserId { get; set; } = 1;
        public long UserRoleId => 0;
        public Roles Role => Roles.Photographer;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
        public TenantContext CurrentTenant => new() { TenantName = "استودیو تست" };
    }

    private static async Task RunAsync(Func<StudioDbContext, StudioUnitOfWork, Current, long, Task> test)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped
        var me = new Current();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options, me, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("desk test", "09120000000", $"dsk-{Guid.NewGuid():N}"[..20] + ".test", "desk test", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(created.Data.TenantId);
            await test(db, uow, me, (await db.Set<User>().SingleAsync(x => x.UserName == "admin")).Id);
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }

    private static User NewUser(string name) => new() { FirstName = name, LastName = "تست", UserName = name, Password = "x", Active = true };
    private static UserRole As(User user, Roles role) => new() { User = user, RoleId = (byte)role, Active = true };

    [Fact]
    public Task The_week_has_only_the_persons_own_sessions_and_shifts() => RunAsync(async (db, uow, me, _) =>
    {
        User ali = NewUser("ali"), sara = NewUser("sara");
        UserRole photo = As(ali, Roles.Photographer), video = As(ali, Roles.Videographer), crane = As(ali, Roles.Crane), other = As(sara, Roles.Photographer);
        var location = new Item { CategoryId = (short)Categories.Location, Title = "شعبه", Active = true };
        db.AddRange(photo, video, crane, other, location);
        await db.SaveChangesAsync();
        var hall = new Item { CategoryId = (short)Categories.Hall, Title = "A", Active = true, ParentId = location.Id };
        var family = new Family { Title = "خانواده نمونه ۰۹۱۲ ۳۴۵ ۶۷۸۹", Active = true, Address = "", Tel = "02112345678" };
        db.AddRange(hall, family);
        await db.SaveChangesAsync();
        var typeId = await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.ProjectType).Select(x => x.Id).FirstAsync();
        var statusId = await db.Set<ProjectStatus>().Select(x => x.Id).FirstAsync();

        // 1405/01/05 is a Wednesday; its week runs from 1405/01/01 (Saturday) to 1405/01/07 (Friday).
        Project NewProject(string title, bool failed = false) => new()
        {
            Title = title, Code = title, Description = "", StatusId = statusId, FamilyId = family.Id, IsFailed = failed,
            ProjectProjectTypes = [new() { ProjectTypeId = typeId }]
        };
        ProjectTime Session(Project project, string date, int hour, params UserRole[] team) => new()
        {
            Project = project, Date = date, Time = TimeSpan.FromHours(hour), Duration = 90, LocationId = location.Id, HallId = hall.Id, StaffsActive = true,
            Staffs = team.Select(x => new ProjectStaff { StaffUserRoleId = x.Id, Fee = new IranianMoney(900) }).ToList()
        };
        var project = NewProject("mine 750000");
        var day = new PersianDate("1405/01/05");
        var canceled = Session(project, "1405/01/05", 20, photo);
        canceled.Schedule = new Schedule
        {
            Date = day.Date, MiladiDate = day.MiladiDate!.Value, Time = TimeSpan.FromHours(20), Duration = 90, Description = "",
            FamilyId = family.Id, HallId = hall.Id, PhotoTopicId = typeId, IsCanceled = true
        };
        db.AddRange(
            Session(project, "1405/01/05", 10, photo, video, other), // both roles, with a co-worker
            Session(project, "1405/1/7", 9, video),                   // an old row without leading zeros
            Session(project, "1405/01/05", 12, other),               // somebody else's
            Session(project, "1405/01/05", 14, crane),               // a role the desk does not show
            Session(project, "1405/01/08", 10, photo),               // next week
            Session(NewProject("failed", failed: true), "1405/01/05", 16, photo),
            canceled);
        StudioWorkDay WorkDay(DateOnly date, bool off, params UserRole[] staff) => new()
        {
            HallId = hall.Id, Year = 1405, Month = 1, Day = (byte)(date.Day - 20), MiladiDate = date, IsOff = off,
            Shifts = [new() { ShiftNumber = 1, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(14),
                Staffs = staff.Select(x => new StudioWorkShiftStaff { StaffUserRoleId = x.Id }).ToList() }]
        };
        db.AddRange(WorkDay(new(2026, 3, 22), false, crane, other), WorkDay(new(2026, 3, 23), true, photo), WorkDay(new(2026, 3, 24), false, other));

        // The hall's appointments: 1405/01/02 has ali's shift from 09:00 to 14:00.
        var hallB = new Item { CategoryId = (short)Categories.Hall, Title = "B", Active = true, ParentId = location.Id };
        db.Add(hallB);
        await db.SaveChangesAsync();
        Schedule Booking(string date, int hour, long hallId, bool cancelled = false, Project? of = null) => new()
        {
            Date = date, MiladiDate = new PersianDate(date).MiladiDate!.Value, Time = TimeSpan.FromHours(hour), Duration = 90, Project = of,
            Description = "بیعانه 900 تماس 02112345678", FamilyId = family.Id, HallId = hallId, PhotoTopicId = typeId, IsCanceled = cancelled
        };
        var own = Booking("1405/01/02", 11, hall.Id, of: project);
        var ownSession = Session(project, "1405/01/02", 11, photo);
        ownSession.Schedule = own;
        db.AddRange(
            Booking("1405/01/02", 9, hall.Id), Booking("1405/01/02", 13, hall.Id),    // in the shift; the second runs past its end
            ownSession,                                                              // on the calendar as his own session
            Booking("1405/01/02", 10, hall.Id, cancelled: true),
            Booking("1405/01/02", 14, hall.Id),                                      // after the shift
            Booking("1405/01/02", 12, hallB.Id),                                     // another hall
            Booking("1405/01/04", 9, hall.Id),                                       // somebody else's shift
            Booking("1405/01/02", 12, hall.Id, of: NewProject("failed too", failed: true)));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        me.UserId = ali.Id;
        var handler = new GetMyDeskWeekQueryHandler(uow, me, me);
        var week = (await handler.Handle(new("1405/01/05"), default)).Data;
        Assert.Equal(("1405/01/01", "1405/01/07", 7), (week.Days[0].Date, week.Days[^1].Date, week.Days.Count));
        Assert.Equal(("1404/12/23", "1405/01/08", "استودیو تست"), (week.PreviousWeek, week.NextWeek, week.StudioName));
        Assert.Equal(["1405/01/02 11:00-12:30", "1405/01/05 10:00-11:30", "1405/01/07 09:00-10:30"], week.Times.Select(x => $"{x.Date} {x.Start}-{x.End}"));
        Assert.Equal((2, "خانواده نمونه", "A", "شعبه"),
            (week.Times[1].Roles.Count, week.Times[1].FamilyTitle, week.Times[1].Hall, week.Times[1].Location));
        Assert.Equal("1405/01/02 09:00-14:00", Assert.Single(week.Shifts.Select(x => $"{x.Date} {x.Start}-{x.End}")));
        Assert.Equal(["09:00-10:30 خانواده نمونه", "13:00-14:30 خانواده نمونه"],
            week.Shifts[0].Appointments.Select(x => $"{x.Start}-{x.End} {x.FamilyTitle}"));

        // Nothing about money, phones or the co-worker leaves the server.
        var json = System.Text.Json.JsonSerializer.Serialize(week, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        Assert.DoesNotContain("900", json);
        Assert.DoesNotContain("02112345678", json);
        Assert.DoesNotContain("mine", json);
        Assert.DoesNotContain("۶۷۸۹", json);
        Assert.DoesNotContain("sara", json);
        Assert.Equal(ErrorType.Validation, (await handler.Handle(new("1405/13/01"), default)).ErrorType);
        Assert.Contains((await handler.Handle(new(), default)).Data.Days, x => x.IsToday);
    });

    [Fact]
    public Task A_follow_up_is_seen_and_completed_only_by_the_person_it_waits_for() => RunAsync(async (db, uow, me, adminId) =>
    {
        User ali = NewUser("ali"), sara = NewUser("sara"), secretary = NewUser("sec");
        var family = new Family { Title = "خانواده نمونه", Active = true, Address = "", Tel = "02112345678" };
        db.AddRange(As(ali, Roles.Photographer), As(sara, Roles.Photographer), As(secretary, Roles.Secretary), family);
        await db.SaveChangesAsync();
        var typeId = await db.Set<Item>().Select(x => x.Id).FirstAsync();
        var today = MyDeskFollowups.Now().Date;

        async Task<(long Track, long Detail)> Case(User next, int days, User by, bool closed = false)
        {
            me.UserId = by.Id; // the author of the entry
            var due = today.AddDays(days);
            var track = new Track
            {
                FamilyId = family.Id, TypeId = typeId, IsCaseClosed = closed,
                Details = [new() { Desc = "تماس با 09121112233، مانده ۵ میلیون", Date = today.ToShamsi(), MiladiDate = today, Time = "10:00",
                    NextDate = due.ToShamsi(), NextMiladiDate = due, NextTime = "11:00", NextTrackById = next.Id }]
            };
            db.Add(track);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            return (track.Id, track.Details.Single().Id);
        }
        var late = await Case(ali, -1, secretary);
        var now = await Case(ali, 0, secretary);
        var later = await Case(ali, 5, ali);
        var others = await Case(sara, 0, secretary);
        var closed = await Case(ali, 0, secretary, closed: true);

        me.UserId = ali.Id;
        var list = (await new GetMyDeskFollowupsQueryHandler(uow, me).Handle(new(), default)).Data;
        Assert.Equal([(late.Track, true, false), (now.Track, false, true), (later.Track, false, false)],
            list.Select(x => (x.TrackId, x.IsOverdue, x.IsToday)));

        // Neither the family's number nor a word of the office's note leaves the server.
        var json = System.Text.Json.JsonSerializer.Serialize(list, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        foreach (var hidden in new[] { "02112345678", "09121112233", "مانده", "تماس" })
            Assert.DoesNotContain(hidden, json);

        async Task<Result> Complete((long Track, long Detail) x)
        {
            db.ChangeTracker.Clear();
            return await new CompleteMyFollowupCommandHandler(uow, me).Handle(new(x.Track, x.Detail, " انجام شد "), default);
        }
        foreach (var refused in new[] { others, closed, (now.Track, late.Detail), (long.MaxValue, now.Detail) })
            Assert.Equal(ErrorType.Conflict, (await Complete(refused)).ErrorType);

        Assert.True((await Complete(now)).Success);
        Assert.Equal(ErrorType.Conflict, (await Complete(now)).ErrorType); // a double tap
        Assert.True((await Complete(later)).Success);
        async Task<TrackDetail> Latest(long track) => await db.Set<TrackDetail>().AsNoTracking().Where(x => x.TrackId == track).OrderByDescending(x => x.Id).FirstAsync();
        var result = await Latest(now.Track);
        Assert.Equal((secretary.Id, today, "انجام شد", ali.Id), (result.NextTrackById, result.NextMiladiDate, result.Desc, result.CreatedById));
        Assert.Equal(adminId, (await Latest(later.Track)).NextTrackById); // assigned by the person themself
        Assert.False((await db.Set<Track>().AsNoTracking().SingleAsync(x => x.Id == now.Track)).IsCaseClosed);
        Assert.Equal(late.Track, Assert.Single((await new GetMyDeskFollowupsQueryHandler(uow, me).Handle(new(), default)).Data).TrackId);
        Assert.False(new CompleteMyFollowupCommandValidator().Validate(new CompleteMyFollowupCommand(1, 1, " ")).IsValid);
    });
}
