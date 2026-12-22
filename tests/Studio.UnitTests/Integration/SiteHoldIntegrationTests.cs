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
[Collection("SiteIntegration")]
public class SiteHoldIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    internal sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id, TenantName = "t" };
    }

    internal sealed class Session(string mobile) : ISiteSessionContext
    {
        public string Mobile { get; } = mobile;
    }

    internal static StudioUnitOfWork NewUow(Tenant tenant)
    {
        var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, tenant);
        return new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
    }

    internal static async Task<T?> ScalarAsync<T>(string sql, params (string Name, object Value)[] args)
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

        var (tenant, tenantId, marker, topicItem, hall) = await SetupAsync();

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
        finally { await CleanupAsync(tenantId, marker, hall, topicItem); }
    }

    internal static async Task<(Tenant Tenant, int TenantId, string Marker, long TopicItem, long Hall)> SetupAsync(
        SitePaymentMode mode = SitePaymentMode.NoPayment, BookingPatternKind kind = BookingPatternKind.Portrait)
    {
        var tenantId = await ScalarAsync<int>("SELECT TOP 1 Id FROM base.Tenant ORDER BY Id");
        Assert.True(tenantId > 0);
        var tenant = new Tenant(tenantId);
        var marker = Guid.NewGuid().ToString("N")[..8];
        long topicItem, hall;

        // A branch with an address, a hall with one shift on two far-future days, a project type offered with a usable path.
        await using var setup = NewUow(tenant);
        var location = new Item($"loc-{marker}") { CategoryId = (short)Categories.Location, Active = true, TenantId = tenantId };
        var type = new Item($"type-{marker}") { CategoryId = (short)Categories.ProjectType, Active = true, TenantId = tenantId };
        var bank = new Item($"bank-{marker}") { CategoryId = (short)Categories.FundAndBank, Active = true, TenantId = tenantId };
        setup.Items.AddRange(location, type, bank);
        await setup.SaveChangesAsync(default);
        var hallItem = new Item($"hall-{marker}") { CategoryId = (short)Categories.Hall, Active = true, ParentId = location.Id, TenantId = tenantId };
        setup.Items.Add(hallItem);
        var pattern = await setup.BookingPatterns.FirstAsync(x => x.Active && x.Kind == kind);
        var topic = new SiteTopic { TenantId = tenantId, ItemId = type.Id, Shown = true, PatternId = pattern.Id };
        setup.SiteTopics.Add(topic);
        setup.LocationProfiles.Add(new LocationProfile { TenantId = tenantId, ItemId = location.Id, City = "c", Address = "a" });
        setup.BankAccountProfiles.Add(new BankAccountProfile { TenantId = tenantId, ItemId = bank.Id, OwnerName = "o", CardNumber = "6037991899971234", ShownOnSite = true });
        await setup.SaveChangesAsync(default);
        setup.HallTopics.Add(new HallTopic { TenantId = tenantId, HallId = hallItem.Id, SiteTopicId = topic.Id, Active = true });
        foreach (var (day, miladi) in new[] { (27, new DateOnly(2032, 3, 17)), (28, new DateOnly(2032, 3, 18)) })
        {
            var workDay = new StudioWorkDay { TenantId = tenantId, HallId = hallItem.Id, Year = 1410, Month = 12, Day = (byte)day, MiladiDate = miladi, ShiftCount = 1 };
            workDay.Shifts.Add(new StudioWorkShift { TenantId = tenantId, ShiftNumber = 1, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0), SlotDuration = 60 });
            setup.StudioWorkDays.Add(workDay);
        }
        var profile = await setup.SiteProfiles.FirstAsync();
        profile.Enabled = true;
        profile.PaymentMode = mode;
        profile.DepositAmount = 500_000;
        await setup.SaveChangesAsync(default);
        (topicItem, hall) = (type.Id, hallItem.Id);
        return (tenant, tenantId, marker, topicItem, hall);
    }

    internal static Task CleanupAsync(int tenantId, string marker, long hall, long topicItem)
        => ScalarAsync<int>("""
            DELETE FROM base.BookingReceipt WHERE BookingRequestId IN (SELECT Id FROM base.BookingRequest WHERE HallId = @h);
            DELETE FROM base.BookingRequest WHERE HallId = @h;
            DELETE FROM base.NotificationSchedule WHERE EntityName = N'Schedule' AND EntityId IN (SELECT Id FROM base.Schedule WHERE HallId = @h);
            DELETE FROM base.Schedule WHERE HallId = @h;
            DELETE FROM base.Child WHERE FamilyId IN (SELECT Id FROM base.Family WHERE Title LIKE '%' + @m + '%');
            DELETE FROM base.Family WHERE Title LIKE '%' + @m + '%';
            DELETE FROM base.Person WHERE LastName LIKE '%' + @m + '%';
            DELETE s FROM base.StudioWorkShift s JOIN base.StudioWorkDay d ON d.Id = s.StudioWorkDayId WHERE d.HallId = @h;
            DELETE FROM base.StudioWorkDay WHERE HallId = @h;
            DELETE FROM base.HallTopic WHERE HallId = @h;
            DELETE FROM base.SiteTopic WHERE ItemId = @t;
            DELETE FROM base.LocationProfile WHERE ItemId = (SELECT ParentId FROM base.Item WHERE Id = @h);
            DELETE FROM base.BankAccountProfile WHERE ItemId IN (SELECT Id FROM base.Item WHERE Title = N'bank-' + @m);
            UPDATE base.SiteProfile SET Enabled = 0, PaymentMode = 0, DepositAmount = 0 WHERE TenantId = @tenant;
            SELECT 0;
            """, ("@h", hall), ("@t", topicItem), ("@tenant", tenantId), ("@m", marker));

    internal static async Task<Studio.Application.Common.Result<SiteHoldDto>> HoldAsync(Tenant tenant, string mobile, long topic, long hall, string date, string start)
    {
        await using var uow = NewUow(tenant);
        return await new CreateSiteHoldCommandHandler(uow, tenant, new Session(mobile), TimeProvider.System)
            .Handle(new CreateSiteHoldCommand(topic, hall, date, start), default);
    }

    internal static async Task<Studio.Application.Common.Result<SiteSubmitResultDto>> SubmitAsync(
        Tenant tenant, string mobile, object data, byte[]? receipt = null)
    {
        await using var uow = NewUow(tenant);
        return await new SubmitSiteRequestCommandHandler(uow, tenant, new Session(mobile), TimeProvider.System)
            .Handle(new SubmitSiteRequestCommand(System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)), receipt), default);
    }

    internal static object Form(Guid id, string hold, string method, string first, string last, string mobile)
        => new { clientRequestId = id, holdCode = hold, paymentMethod = method,
                 parent = new { firstName = first, lastName = last, birthDate = "1370/05/10", gender = "male", mobile } };

    [Fact]
    public async Task Without_payment_a_new_customer_gets_a_family_and_a_confirmed_appointment_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.NoPayment);
        try
        {
            var mobile = "09125550001";
            var hold = await HoldAsync(tenant, mobile, topic, hall, "1410/12/28", "10:00");
            Assert.True(hold.Success, hold.Message);
            Assert.Equal(["none"], hold.Data.Payment.Methods);
            Assert.Equal("portrait", hold.Data.PatternKey); // the default path of the setup; the site corrects a stale saved path from it

            var id = Guid.NewGuid();
            var first = await SubmitAsync(tenant, mobile, Form(id, hold.Data.HoldCode, "none", "نو", "تست" + marker, mobile));
            Assert.True(first.Success, first.Message);
            Assert.Equal(SiteRequestStates.Confirmed, first.Data.Status);

            // Pressing the button twice, and sending again with another request id, return the same request.
            var twice = await SubmitAsync(tenant, mobile, Form(id, hold.Data.HoldCode, "none", "نو", "تست" + marker, mobile));
            var other = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "none", "نو", "تست" + marker, mobile));
            Assert.Equal(first.Data.TrackingCode, twice.Data.TrackingCode);
            Assert.Equal(first.Data.TrackingCode, other.Data.TrackingCode);
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.Schedule WHERE HallId = @h AND IsCanceled = 0", ("@h", hall)));
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.Person WHERE Mobile = @m", ("@m", mobile)));
            Assert.Equal(0, await ScalarAsync<int>("SELECT CAST(RequiredGetDeposit AS int) FROM base.Schedule WHERE HallId = @h", ("@h", hall)));

            // The time is taken for everyone else now, and the status page shows no identity.
            var late = await HoldAsync(tenant, "09125550002", topic, hall, "1410/12/28", "10:00");
            Assert.False(late.Success);
            await using var uow = NewUow(tenant);
            var status = await new GetSiteRequestStatusQueryHandler(uow, TimeProvider.System).Handle(new GetSiteRequestStatusQuery(first.Data.TrackingCode), default);
            Assert.Equal(SiteRequestStates.Confirmed, status.Data.Status);
            Assert.DoesNotContain(typeof(SiteRequestStatusDto).GetProperties(), p => p.Name.Contains("Name") || p.Name.Contains("Mobile"));
        }
        finally { await CleanupAsync(tenantId, marker, hall, topic); }
    }

    [Fact]
    public async Task An_existing_family_is_never_changed_and_the_typed_data_stays_on_the_request()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.NoPayment);
        try
        {
            var mobile = "09125550003";
            long familyId;
            await using (var setup = NewUow(tenant))
            {
                var father = new Person { FirstName = "قدیمی", LastName = "اصلی" + marker, Mobile = mobile, Gender = Gender.Male };
                var family = new Family { Title = "خانواده " + marker, Active = true, Address = "", Father = father };
                setup.Families.Add(family);
                await setup.SaveChangesAsync(default);
                familyId = family.Id;
            }

            var hold = await HoldAsync(tenant, mobile, topic, hall, "1410/12/27", "11:00");
            var result = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "none", "کسِ دیگر", "نام" + marker, mobile));
            Assert.True(result.Success, result.Message);

            Assert.Equal(familyId, await ScalarAsync<long>("SELECT FamilyId FROM base.Schedule WHERE HallId = @h", ("@h", hall)));
            Assert.Equal("قدیمی", await ScalarAsync<string>("SELECT FirstName FROM base.Person WHERE Mobile = @m", ("@m", mobile)));
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.Person WHERE Mobile = @m", ("@m", mobile)));
            var json = await ScalarAsync<string>("SELECT PeopleJson FROM base.BookingRequest WHERE HallId = @h AND Status = 5", ("@h", hall));
            Assert.Contains("کسِ دیگر", System.Text.RegularExpressions.Regex.Unescape(json!));
        }
        finally { await CleanupAsync(tenantId, marker, hall, topic); }
    }

    [Fact]
    public async Task With_a_receipt_the_request_waits_for_staff_and_a_method_the_studio_did_not_enable_is_refused()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Receipt);
        try
        {
            var mobile = "09125550004";
            var hold = await HoldAsync(tenant, mobile, topic, hall, "1410/12/28", "10:00");
            Assert.Equal(["receipt"], hold.Data.Payment.Methods);
            Assert.Equal(500_000, hold.Data.Payment.DepositAmount);
            Assert.Single(hold.Data.Payment.Accounts);

            byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
            var noReceipt = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "receipt", "ا", "ب" + marker, mobile));
            var wrongMethod = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "none", "ا", "ب" + marker, mobile), png);
            Assert.False(noReceipt.Success);
            Assert.False(wrongMethod.Success);
            Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM base.Schedule WHERE HallId = @h", ("@h", hall)));

            var ok = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "receipt", "ا", "ب" + marker, mobile), png);
            Assert.True(ok.Success, ok.Message);
            Assert.Equal(SiteRequestStates.Pending, ok.Data.Status);
            Assert.Equal(1, await ScalarAsync<int>("SELECT CAST(RequiredGetDeposit AS int) FROM base.Schedule WHERE HallId = @h", ("@h", hall)));
            Assert.Equal(500_000m, await ScalarAsync<decimal>("SELECT DepositAmount FROM base.BookingRequest WHERE HallId = @h", ("@h", hall)));
            Assert.Equal("image/png", await ScalarAsync<string>("SELECT ContentType FROM base.BookingReceipt"));
        }
        finally { await CleanupAsync(tenantId, marker, hall, topic); }
    }
}
