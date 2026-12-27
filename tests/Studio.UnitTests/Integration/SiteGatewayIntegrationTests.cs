using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Features.Site.Public;
using BookingRequestStatus = Studio.Domain.Entities.BookingRequestStatus;
using SitePaymentMode = Studio.Domain.Entities.SitePaymentMode;
using Studio.Domain.Enums;
using static Studio.UnitTests.Integration.SiteHoldIntegrationTests;

namespace Studio.UnitTests.Integration;

/// <summary>
/// W2-09/W2-11 on a real SQL Server (opt-in, <c>STUDIO_INTEGRATION_DB</c>, a throwaway database): a gateway booking waits for
/// payment with a deposit link, the expiry job cancels an unpaid one with its own cause (and removes a family made only for it),
/// and a paid one is never cancelled. The gateway itself is not called: no payment session is open in these tests.
/// </summary>
[Collection("SiteIntegration")]
public class SiteGatewayIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class ClockAt(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>Must not be needed: it is only asked to verify open gateway sessions, and the tests open none.</summary>
    private sealed class NoGateway : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new InvalidOperationException("the gateway must not be called");
        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new InvalidOperationException("the gateway must not be called");
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new InvalidOperationException("the gateway must not be called");
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    private sealed record Restore(string? BookingUrl, string? GatewayName, string? MerchantCode);

    /// <summary>A studio whose gateway is configured and whose booking website has an address; returns what to put back.</summary>
    private static async Task<Restore> ConfigureGatewayAsync(int tenantId)
    {
        var booking = await ScalarAsync<string>("SELECT BookingUrl FROM base.Tenant WHERE Id = @t", ("@t", tenantId));
        var name = await ScalarAsync<string>("SELECT [Value] FROM base.Setting WHERE TenantId = @t AND [Key] = N'PaymentGatewayName'", ("@t", tenantId));
        var code = await ScalarAsync<string>("SELECT [Value] FROM base.Setting WHERE TenantId = @t AND [Key] = N'MerchentCode'", ("@t", tenantId));
        await SetSettingAsync(tenantId, "PaymentGatewayName", "Zarinpal");
        await SetSettingAsync(tenantId, "MerchentCode", "00000000-0000-0000-0000-000000000000");
        await ScalarAsync<int>("UPDATE base.Tenant SET BookingUrl = N'site-it.example.ir' WHERE Id = @t; SELECT 0", ("@t", tenantId));
        return new Restore(booking, name, code);
    }

    private static Task SetSettingAsync(int tenantId, string key, string? value) => ScalarAsync<int>("""
        IF @v IS NULL DELETE FROM base.Setting WHERE TenantId = @t AND [Key] = @k;
        ELSE IF EXISTS (SELECT 1 FROM base.Setting WHERE TenantId = @t AND [Key] = @k) UPDATE base.Setting SET [Value] = @v WHERE TenantId = @t AND [Key] = @k;
        ELSE INSERT base.Setting (TenantId, [Key], [Value]) VALUES (@t, @k, @v);
        SELECT 0
        """, ("@t", tenantId), ("@k", key), ("@v", value ?? (object)DBNull.Value));

    private static async Task CleanupGatewayAsync(int tenantId, string marker, long hall, long topic, Restore restore)
    {
        await ScalarAsync<int>("""
            DELETE FROM base.[Transaction] WHERE ScheduleId IN (SELECT Id FROM base.Schedule WHERE HallId = @h);
            DELETE FROM base.ShortUrl WHERE TypeEntityId IN (SELECT Id FROM base.Schedule WHERE HallId = @h) AND ShortUrlType = @type;
            SELECT 0
            """, ("@h", hall), ("@type", (int)ShortUrlTypes.ScheduleDeposit));
        await CleanupAsync(tenantId, marker, hall, topic);
        await ScalarAsync<int>("""
            DELETE FROM base.Item WHERE CategoryId = @c AND Title = @title AND TenantId = @t
                AND NOT EXISTS (SELECT 1 FROM base.Schedule WHERE CancelCauseId = base.Item.Id);
            UPDATE base.Tenant SET BookingUrl = @w WHERE Id = @t;
            SELECT 0
            """, ("@c", (int)Categories.ScheduleCancelationReason), ("@title", SitePaymentFinalizer.CancelCauseTitle), ("@t", tenantId),
            ("@w", restore.BookingUrl ?? (object)DBNull.Value));
        await SetSettingAsync(tenantId, "PaymentGatewayName", restore.GatewayName);
        await SetSettingAsync(tenantId, "MerchentCode", restore.MerchantCode);
    }

    private sealed record Booked(Tenant Tenant, long Hall, long ScheduleId, long RequestId, string Code);

    private static async Task<Booked> SubmitGatewayAsync(Tenant tenant, string marker, long topic, long hall, string mobile, string time)
    {
        var hold = await HoldAsync(tenant, mobile, topic, hall, "1410/12/28", time);
        Assert.True(hold.Success, hold.Message);
        Assert.Contains("gateway", hold.Data.Payment.Methods);
        var sent = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "gateway", "نو", "درگاه" + marker, mobile));
        Assert.True(sent.Success, sent.Message);
        var scheduleId = await ScalarAsync<long>("SELECT ScheduleId FROM base.BookingRequest WHERE PublicCode = @c", ("@c", sent.Data.TrackingCode));
        var requestId = await ScalarAsync<long>("SELECT Id FROM base.BookingRequest WHERE PublicCode = @c", ("@c", sent.Data.TrackingCode));
        return new Booked(tenant, hall, scheduleId, requestId, sent.Data.TrackingCode);
    }

    private static async Task<Studio.Application.Common.Result<bool>> ExpireAsync(Tenant tenant, long requestId, DateTimeOffset now)
    {
        await using var uow = NewUow(tenant);
        return await new ExpireSiteBookingCommandHandler(uow, new NoGateway(), tenant, new ClockAt(now), NullLogger<ExpireSiteBookingCommandHandler>.Instance)
            .Handle(new ExpireSiteBookingCommand(requestId), default);
    }

    [Fact]
    public async Task Gateway_submit_makes_a_waiting_request_with_a_deposit_link_and_a_new_family()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Gateway);
        var restore = await ConfigureGatewayAsync(tenantId);
        try
        {
            var before = DateTime.UtcNow;
            var b = await SubmitGatewayAsync(tenant, marker, topic, hall, "09125551001", "10:00");

            Assert.Equal((byte)BookingRequestStatus.AwaitingPayment, await ScalarAsync<byte>("SELECT Status FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId)));
            Assert.True(await ScalarAsync<bool>("SELECT FamilyCreated FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId)));
            Assert.Equal(500_000m, await ScalarAsync<decimal>("SELECT DepositAmount FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId)));
            // The payment deadline is a full hold window from now.
            var expires = await ScalarAsync<DateTime>("SELECT ExpiresUtc FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId));
            Assert.InRange(expires, before.AddMinutes(19), before.AddMinutes(21));

            // The appointment exists and waits for its deposit; one active deposit link points at it, on the website origin.
            Assert.True(await ScalarAsync<bool>("SELECT RequiredGetDeposit FROM base.Schedule WHERE Id = @s", ("@s", b.ScheduleId)));
            Assert.False(await ScalarAsync<bool>("SELECT IsCanceled FROM base.Schedule WHERE Id = @s", ("@s", b.ScheduleId)));
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.ShortUrl WHERE TypeEntityId = @s AND ShortUrlType = @t AND IsActive = 1",
                ("@s", b.ScheduleId), ("@t", (int)ShortUrlTypes.ScheduleDeposit)));
            var url = await ScalarAsync<string>("SELECT Url FROM base.ShortUrl WHERE TypeEntityId = @s AND ShortUrlType = @t", ("@s", b.ScheduleId), ("@t", (int)ShortUrlTypes.ScheduleDeposit));
            Assert.StartsWith("https://site-it.example.ir/pay/", url);
            // The amount in the link is the server's setting, never the customer's.
            var json = await ScalarAsync<string>("SELECT JsonData FROM base.ShortUrl WHERE TypeEntityId = @s AND ShortUrlType = @t", ("@s", b.ScheduleId), ("@t", (int)ShortUrlTypes.ScheduleDeposit));
            Assert.Contains("500000", json);

            // The customer sees "payment"; the time is taken for everyone else; no SMS was staged.
            await using var uow = NewUow(tenant);
            var status = await new GetSiteRequestStatusQueryHandler(uow, TimeProvider.System).Handle(new GetSiteRequestStatusQuery(b.Code), default);
            Assert.Equal(SiteRequestStates.Payment, status.Data.Status);
            Assert.False((await HoldAsync(tenant, "09125551002", topic, hall, "1410/12/28", "10:00")).Success);
            Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM base.NotificationSchedule WHERE EntityName = N'Schedule' AND EntityId = @s", ("@s", b.ScheduleId)));
        }
        finally { await CleanupGatewayAsync(tenantId, marker, hall, topic, restore); }
    }

    [Fact]
    public async Task An_unpaid_booking_is_cancelled_after_its_deadline_with_its_own_cause_and_its_new_family_is_removed()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Gateway);
        var restore = await ConfigureGatewayAsync(tenantId);
        try
        {
            var b = await SubmitGatewayAsync(tenant, marker, topic, hall, "09125551003", "10:00");
            var familyId = await ScalarAsync<long>("SELECT FamilyId FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId));

            // Before the deadline nothing happens.
            var early = await ExpireAsync(tenant, b.RequestId, DateTimeOffset.UtcNow);
            Assert.True(early.Success, early.Message);
            Assert.False(early.Data);
            Assert.False(await ScalarAsync<bool>("SELECT IsCanceled FROM base.Schedule WHERE Id = @s", ("@s", b.ScheduleId)));

            var late = DateTimeOffset.UtcNow.AddHours(1);
            var done = await ExpireAsync(tenant, b.RequestId, late);
            Assert.True(done.Success, done.Message);
            Assert.True(done.Data);

            Assert.True(await ScalarAsync<bool>("SELECT IsCanceled FROM base.Schedule WHERE Id = @s", ("@s", b.ScheduleId)));
            Assert.Equal(SitePaymentFinalizer.CancelCauseTitle, await ScalarAsync<string>(
                "SELECT i.Title FROM base.Schedule s JOIN base.Item i ON i.Id = s.CancelCauseId WHERE s.Id = @s", ("@s", b.ScheduleId)));
            Assert.Equal((byte)BookingRequestStatus.Expired, await ScalarAsync<byte>("SELECT Status FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId)));
            Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM base.ShortUrl WHERE TypeEntityId = @s AND ShortUrlType = @t AND IsActive = 1",
                ("@s", b.ScheduleId), ("@t", (int)ShortUrlTypes.ScheduleDeposit)));
            // No cancellation SMS, and the family made only for this request is gone from the customer list.
            Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM base.NotificationSchedule WHERE EntityName = N'Schedule' AND EntityId = @s", ("@s", b.ScheduleId)));
            Assert.True(await ScalarAsync<bool>("SELECT Deleted FROM base.Family WHERE Id = @f", ("@f", familyId)));

            // The time is free again, and a second run changes nothing.
            Assert.True((await HoldAsync(tenant, "09125551004", topic, hall, "1410/12/28", "10:00")).Success);
            var again = await ExpireAsync(tenant, b.RequestId, late);
            Assert.True(again.Success);
            Assert.False(again.Data);
        }
        finally { await CleanupGatewayAsync(tenantId, marker, hall, topic, restore); }
    }

    [Fact]
    public async Task An_existing_family_is_kept_when_its_unpaid_booking_is_cancelled()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Gateway);
        var restore = await ConfigureGatewayAsync(tenantId);
        try
        {
            var mobile = "09125551005";
            await using (var setup = NewUow(tenant))
            {
                var father = new Studio.Domain.Entities.Person { FirstName = "قدیمی", LastName = "اصلی" + marker, Mobile = mobile, Gender = Gender.Male };
                setup.Families.Add(new Studio.Domain.Entities.Family { Title = "خانواده " + marker, Active = true, Address = "", Father = father });
                await setup.SaveChangesAsync(default);
            }
            var b = await SubmitGatewayAsync(tenant, marker, topic, hall, mobile, "11:00");
            Assert.False(await ScalarAsync<bool>("SELECT FamilyCreated FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId)));
            var familyId = await ScalarAsync<long>("SELECT FamilyId FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId));

            var done = await ExpireAsync(tenant, b.RequestId, DateTimeOffset.UtcNow.AddHours(1));
            Assert.True(done.Success && done.Data, done.Message);
            Assert.False(await ScalarAsync<bool>("SELECT Deleted FROM base.Family WHERE Id = @f", ("@f", familyId)));
        }
        finally { await CleanupGatewayAsync(tenantId, marker, hall, topic, restore); }
    }

    [Fact]
    public async Task A_paid_booking_is_never_cancelled_by_the_expiry()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Gateway);
        var restore = await ConfigureGatewayAsync(tenantId);
        try
        {
            var b = await SubmitGatewayAsync(tenant, marker, topic, hall, "09125551006", "10:00");
            var familyId = await ScalarAsync<long>("SELECT FamilyId FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId));

            // The deposit reached the ledger (the callback credits it through the existing payment path).
            await ScalarAsync<int>("""
                INSERT base.[Transaction] (TenantId, FamilyId, ScheduleId, BedPrice, BesPrice, Date, MiladiDate, PayRegard, CreatedById)
                VALUES (@t, @f, @s, 0, 500000, '1410/12/20', '2032-03-10', @regard, 1);
                SELECT 0
                """, ("@t", tenantId), ("@f", familyId), ("@s", b.ScheduleId), ("@regard", (int)PayRegards.ScheduleDeposit));

            var done = await ExpireAsync(tenant, b.RequestId, DateTimeOffset.UtcNow.AddHours(1));
            Assert.True(done.Success, done.Message);
            Assert.False(done.Data); // nothing was cancelled

            Assert.False(await ScalarAsync<bool>("SELECT IsCanceled FROM base.Schedule WHERE Id = @s", ("@s", b.ScheduleId)));
            Assert.Equal((byte)BookingRequestStatus.Confirmed, await ScalarAsync<byte>("SELECT Status FROM base.BookingRequest WHERE Id = @r", ("@r", b.RequestId)));
            Assert.False(await ScalarAsync<bool>("SELECT Deleted FROM base.Family WHERE Id = @f", ("@f", familyId)));
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.ShortUrl WHERE TypeEntityId = @s AND ShortUrlType = @t AND IsActive = 1",
                ("@s", b.ScheduleId), ("@t", (int)ShortUrlTypes.ScheduleDeposit)));
        }
        finally { await CleanupGatewayAsync(tenantId, marker, hall, topic, restore); }
    }
}
