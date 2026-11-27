using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Commands.CreateApointment;
using Studio.Domain.Events;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// SEC-S01: a public booking that claims a deposit for an existing family must not post anything to the ledger.
/// Opt-in (<c>STUDIO_INTEGRATION_DB</c>); needs a tenant with an active project type and a family whose mobile is
/// unique. Runs the real handler with a no-op event dispatcher (no SMS), then deletes the booking it created.
/// </summary>
public class OnlineBookingIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }

    private sealed class NoEvents : IDomainEventDispatcher
    {
        public Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct) => Task.CompletedTask;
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
    public async Task Claimed_deposit_for_an_existing_family_creates_no_ledger_entry()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        // A tenant with an active project type, and one of its families with a mobile no other family uses.
        var candidate = await ScalarAsync<string>("""
            SELECT TOP 1 CONCAT(f.TenantId, '|', f.Id, '|', p.Mobile)
            FROM base.Family f JOIN base.Person p ON p.Id = f.FatherId
            WHERE f.Deleted = 0 AND p.Mobile LIKE '09_________'
              AND EXISTS (SELECT 1 FROM base.Item i WHERE i.TenantId = f.TenantId AND i.CategoryId = 80 AND i.Active = 1 AND i.Deleted = 0)
              AND (SELECT COUNT(*) FROM base.Family f2 LEFT JOIN base.Person fa ON fa.Id = f2.FatherId LEFT JOIN base.Person mo ON mo.Id = f2.MotherId
                   WHERE f2.TenantId = f.TenantId AND f2.Deleted = 0 AND (fa.Mobile = p.Mobile OR mo.Mobile = p.Mobile)) = 1
            ORDER BY f.Id DESC
            """);
        Assert.False(string.IsNullOrEmpty(candidate), "integration DB needs a family with a unique father mobile and an active project type");
        var parts = candidate!.Split('|');
        var (tenantId, familyId, mobile) = (int.Parse(parts[0]), long.Parse(parts[1]), parts[2]);

        long scheduleId = 0;
        try
        {
            var tenant = new Tenant(tenantId);
            await using var db = new StudioDbContext(
                new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
                TestStudioDbContext.NoUserService, tenant);
            var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
            var handler = new CreateApointmentHandler(uow, tenant, new NoEvents(),
                new Studio.Application.Features.Schedules.Notifications.ScheduleNotifications(uow));

            // APP-203: online bookings respect the tenant's work hours and slot interval — book at the start of the
            // working day for one interval.
            var workStart = await ScalarAsync<string>(
                "SELECT TOP 1 [Value] FROM base.Setting WHERE TenantId = @t AND [Key] = N'WorkStartTime'", ("@t", tenantId));
            var interval = await ScalarAsync<string>(
                "SELECT TOP 1 [Value] FROM base.Setting WHERE TenantId = @t AND [Key] = N'SlotIntervalMinutes'", ("@t", tenantId));
            var start = TimeSpan.TryParse(workStart, out var ws) ? ws : new TimeSpan(10, 0, 0);
            var duration = int.TryParse(interval, out var iv) && iv > 0 ? iv : 60;

            var result = await handler.Handle(new CreateApointmentCommand
            {
                Date = "1410/12/28",                  // far future, outside real bookings
                Time = start,
                Duration = duration,
                Title = "SEC-S01 integration test",
                Mobile = mobile,
                DepositPrice = 987_654_321
            }, default);

            Assert.True(result.Success, result.Message);
            scheduleId = result.Data;

            Assert.Equal(familyId, await ScalarAsync<long>("SELECT FamilyId FROM base.Schedule WHERE Id = @id", ("@id", scheduleId)));
            Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM base.[Transaction] WHERE ScheduleId = @id", ("@id", scheduleId)));
            var description = await ScalarAsync<string>("SELECT Description FROM base.Schedule WHERE Id = @id", ("@id", scheduleId));
            Assert.StartsWith(OnlineBookingNote.Marker, description);
            Assert.Contains("در دفتر مالی ثبت نشده", description);
        }
        finally
        {
            if (scheduleId > 0)
                await ScalarAsync<int>("DELETE FROM base.NotificationSchedule WHERE EntityName = N'Schedule' AND EntityId = @id AND TenantId = @t; DELETE FROM base.Schedule WHERE Id = @id AND TenantId = @t; SELECT @@ROWCOUNT;", ("@id", scheduleId), ("@t", tenantId));
        }
    }
}
