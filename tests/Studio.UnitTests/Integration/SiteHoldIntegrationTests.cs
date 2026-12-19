using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// W2-05: of many customers choosing the same time at once, exactly one gets it; the others are told it is taken. Opt-in
/// (<c>STUDIO_INTEGRATION_DB</c>, a throwaway database): it builds its own studio data under the first tenant and removes it.
/// </summary>
public class SiteHoldIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id, TenantName = "t" };
    }

    private sealed class Session(string mobile) : ISiteSessionContext
    {
        public string Mobile { get; } = mobile;
    }

    private static StudioUnitOfWork NewUow(Tenant tenant)
    {
        var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, tenant);
        return new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
    }

    private static async Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] args)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in args) command.Parameters.AddWithValue(name, value);
        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? default : (T)result;
    }

    [Fact]
    public async Task Twenty_customers_choosing_one_time_get_it_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var tenantId = await ScalarAsync<int>("SELECT TOP 1 Id FROM base.Tenant ORDER BY Id");
        Assert.True(tenantId > 0);
        var tenant = new Tenant(tenantId);
        var marker = Guid.NewGuid().ToString("N")[..8];
        long topicItem, hall;

        // A branch with an address, a hall with one shift on a far-future day, a project type offered with a usable path.
        await using (var setup = NewUow(tenant))
        {
            var location = new Item($"loc-{marker}") { CategoryId = (short)Categories.Location, Active = true, TenantId = tenantId };
            var type = new Item($"type-{marker}") { CategoryId = (short)Categories.ProjectType, Active = true, TenantId = tenantId };
            setup.Items.AddRange(location, type);
            await setup.SaveChangesAsync(default);
            var hallItem = new Item($"hall-{marker}") { CategoryId = (short)Categories.Hall, Active = true, ParentId = location.Id, TenantId = tenantId };
            setup.Items.Add(hallItem);
            var pattern = await setup.BookingPatterns.FirstAsync(x => x.Active);
            var topic = new SiteTopic { TenantId = tenantId, ItemId = type.Id, Shown = true, PatternId = pattern.Id };
            setup.SiteTopics.Add(topic);
            setup.LocationProfiles.Add(new LocationProfile { TenantId = tenantId, ItemId = location.Id, City = "c", Address = "a" });
            await setup.SaveChangesAsync(default);
            setup.HallTopics.Add(new HallTopic { TenantId = tenantId, HallId = hallItem.Id, SiteTopicId = topic.Id, Active = true });
            var day = new StudioWorkDay { TenantId = tenantId, HallId = hallItem.Id, Year = 1410, Month = 12, Day = 28, MiladiDate = new DateOnly(2032, 3, 18), ShiftCount = 1 };
            day.Shifts.Add(new StudioWorkShift { TenantId = tenantId, ShiftNumber = 1, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0), SlotDuration = 60 });
            setup.StudioWorkDays.Add(day);
            var profile = await setup.SiteProfiles.FirstAsync();
            profile.Enabled = true;
            await setup.SaveChangesAsync(default);
            (topicItem, hall) = (type.Id, hallItem.Id);
        }

        try
        {
            var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Run(async () =>
            {
                await using var uow = NewUow(tenant);
                var handler = new CreateSiteHoldCommandHandler(uow, tenant, new Session($"0912000{i:0000}"), TimeProvider.System);
                return await handler.Handle(new CreateSiteHoldCommand(topicItem, hall, "1410/12/28", "10:00"), default);
            })));

            Assert.True(results.Count(r => r.Success) == 1, string.Join(" | ", results.Select(r => r.Success ? "ok" : r.Message)));
            Assert.All(results.Where(r => !r.Success), r => Assert.Equal(CreateSiteHoldCommandHandler.SlotTaken, r.Message));
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.BookingRequest WHERE HallId = @h AND Status = 1", ("@h", hall)));

            // The panel's own booking sees the hold: the same hall (or no hall) is taken, another time or hall is not.
            await using (var panel = NewUow(tenant))
            {
                var at = (string date, int fromHour, long? hallId) => Studio.Application.Features.Schedules.ScheduleAvailability
                    .IsSlotHeldAsync(panel, date, new TimeSpan(fromHour, 30, 0), new TimeSpan(fromHour + 1, 0, 0), hallId, default);
                Assert.True(await at("1410/12/28", 10, hall));
                Assert.True(await at("1410/12/28", 10, null));
                Assert.False(await at("1410/12/28", 11, hall));
                Assert.False(await at("1410/12/28", 10, hall + 1000));
                Assert.False(await at("1410/12/27", 10, hall));
            }

            // The same customer choosing again moves their hold instead of keeping two.
            var winner = results.Single(r => r.Success).Data;
            await using var again = NewUow(tenant);
            var mobile = await ScalarAsync<string>("SELECT Mobile FROM base.BookingRequest WHERE HallId = @h AND Status = 1", ("@h", hall));
            var moved = await new CreateSiteHoldCommandHandler(again, tenant, new Session(mobile!), TimeProvider.System)
                .Handle(new CreateSiteHoldCommand(topicItem, hall, "1410/12/28", "11:00"), default);
            Assert.True(moved.Success, moved.Message);
            Assert.NotEqual(winner.HoldCode, moved.Data.HoldCode);
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.BookingRequest WHERE HallId = @h AND Status = 1", ("@h", hall)));
        }
        finally
        {
            await ScalarAsync<int>("""
                DELETE FROM base.BookingRequest WHERE HallId = @h;
                DELETE s FROM base.StudioWorkShift s JOIN base.StudioWorkDay d ON d.Id = s.StudioWorkDayId WHERE d.HallId = @h;
                DELETE FROM base.StudioWorkDay WHERE HallId = @h;
                DELETE FROM base.HallTopic WHERE HallId = @h;
                DELETE FROM base.SiteTopic WHERE ItemId = @t;
                DELETE FROM base.LocationProfile WHERE ItemId = (SELECT ParentId FROM base.Item WHERE Id = @h);
                UPDATE base.SiteProfile SET Enabled = 0 WHERE TenantId = @tenant;
                SELECT 0;
                """, ("@h", hall), ("@t", topicItem), ("@tenant", tenantId));
            // The three Items are soft-deletable and harmless in a throwaway database; they are left in place.
        }
    }
}
