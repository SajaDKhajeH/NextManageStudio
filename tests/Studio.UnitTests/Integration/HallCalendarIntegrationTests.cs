using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Features.Dashboard.Queries.GetDayCounts;
using Studio.Application.Features.ShiftSchedules.Commands;
using Studio.Application.Features.ShiftSchedules.Dtos;
using Studio.Application.Features.ShiftSchedules.Queries;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The calendar of one hall never changes another hall (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied).
/// Seeds a throw-away tenant inside the test's own transaction and rolls it back.
/// </summary>
public class HallCalendarIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Saving_the_calendar_of_a_hall_leaves_the_other_halls_alone()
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
                new CreateTenantCommand("hall test", "09120000000", $"hal-{Guid.NewGuid():N}"[..20] + ".test", "hall test", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(created.Data.TenantId);

            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == created.Data.TenantId && x.UserName == "admin");
            Item NewHall(string title) => new() { CategoryId = (short)Categories.Hall, Title = title, Active = true, CreatedById = admin.Id };
            var hallA = NewHall("الف");
            var hallB = NewHall("ب");
            var hallWithoutCalendar = NewHall("ج");
            db.AddRange(hallA, hallB, hallWithoutCalendar);
            await db.SaveChangesAsync();

            await SaveAsync(hallA.Id, Day(1), Day(2));
            await SaveAsync(hallB.Id, Day(1), Day(2));
            await SaveAsync(hallA.Id, Day(1, start: "10:00"), Day(2, off: true));

            var calendarB = (await new GetMonthScheduleQueryHandler(uow).Handle(
                new GetMonthScheduleQuery { HallId = hallB.Id, Year = 1405, Month = 7 }, default)).Data;
            Assert.Equal(["09:00", "09:00"], calendarB.Select(x => x.Shift1.StartTime));
            Assert.DoesNotContain(calendarB, x => x.IsOff);

            Assert.Equal("1405/07/02", await ClosedAsync(hallA.Id));
            Assert.Equal("", await ClosedAsync(hallB.Id));
            Assert.Equal("", await ClosedAsync(hallWithoutCalendar.Id));
        }
        finally
        {
            await outer.RollbackAsync();
        }

        async Task SaveAsync(long hallId, params WorkDayScheduleDto[] days)
        {
            var saved = await new SaveMonthScheduleCommandHandler(uow).Handle(
                new SaveMonthScheduleCommand { HallId = hallId, Year = 1405, Month = 7, ScheduleDays = [.. days] }, default);
            Assert.True(saved.Success, saved.Message);
        }

        async Task<string> ClosedAsync(long hallId)
            => string.Join(',', (await new GetDayCountsQueryHandler(uow).Handle(
                new GetDayCountsQuery(hallId, ["1405/07/01", "1405/07/02"]), default)).Where(x => x.IsOff).Select(x => x.Date));
    }

    private static WorkDayScheduleDto Day(int day, bool off = false, string start = "09:00") => new()
    {
        Day = day, IsOff = off, ShiftCount = 1, Shift1 = new WorkShiftDto { StartTime = start, EndTime = "14:00", SlotDuration = 60, Staff = [] }
    };
}
