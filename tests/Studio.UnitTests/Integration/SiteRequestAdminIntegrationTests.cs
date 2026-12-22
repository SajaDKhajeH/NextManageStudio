using MediatR;
using Studio.Application.Common;
using Studio.Application.Features.Site;
using Studio.Application.Features.Site.Admin;
using Studio.Application.Features.Site.Public;
using Tenant = Studio.UnitTests.Integration.SiteHoldIntegrationTests.Tenant;
using Studio.Domain.Enums;
using Studio.Application.Common.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using static Studio.UnitTests.Integration.SiteHoldIntegrationTests;
using BookingRequestStatus = Studio.Domain.Entities.BookingRequestStatus;
using SitePaymentMode = Studio.Domain.Entities.SitePaymentMode;

namespace Studio.UnitTests.Integration;

/// <summary>
/// W4-05 on a real SQL Server (opt-in, <c>STUDIO_INTEGRATION_DB</c>, a throwaway database): two people approving the same receipt
/// at once record one payment; a failed payment puts the request back; refusing cancels the appointment with its own cause
/// and hides (soft-deletes) a family made only for the request. The payment command itself is stubbed (it has its own tests).
/// </summary>
[Collection("SiteIntegration")]
public class SiteRequestAdminIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class AllowAll : ISiteRequestAccess
    {
        public Task<bool> CanManageAsync(CancellationToken ct) => Task.FromResult(true);
    }

    private sealed class CountingPayments(bool succeed) : ISender
    {
        public int Calls;
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref Calls);
            Thread.Sleep(300); // a slow payment: the second approver arrives meanwhile
            object result = succeed ? Result<long>.Ok(1) : Result<long>.Failed("payment failed");
            return Task.FromResult((TResponse)result);
        }
        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new InvalidOperationException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

    private static async Task<(long RequestId, long ScheduleId, long PayType)> ReceiptRequestAsync(Tenant tenant, int tenantId, string marker, long topic, long hall, string mobile)
    {
        var hold = await HoldAsync(tenant, mobile, topic, hall, "1410/12/28", "10:00");
        Assert.True(hold.Success, hold.Message);
        var sent = await SubmitAsync(tenant, mobile, Form(Guid.NewGuid(), hold.Data.HoldCode, "receipt", "ا", "ب" + marker, mobile), Png);
        Assert.True(sent.Success, sent.Message);
        var requestId = await ScalarAsync<long>("SELECT Id FROM base.BookingRequest WHERE PublicCode = @c", ("@c", sent.Data.TrackingCode));
        var scheduleId = await ScalarAsync<long>("SELECT ScheduleId FROM base.BookingRequest WHERE Id = @r", ("@r", requestId));
        var payType = await ScalarAsync<long>("""
            INSERT base.Item (TenantId, CategoryId, Title, Active, Priority, CreatedById) OUTPUT INSERTED.Id VALUES (@t, @c, @title, 1, 0, 1)
            """, ("@t", tenantId), ("@c", (int)Categories.PayType), ("@title", "pt-" + marker));
        return (requestId, scheduleId, payType);
    }

    private static async Task CleanupRequestsAsync(int tenantId, string marker, long hall, long topic)
    {
        await ScalarAsync<int>("""
            DELETE FROM base.Item WHERE TenantId = @t AND Title IN (@pt, @cause) AND NOT EXISTS (SELECT 1 FROM base.Schedule WHERE CancelCauseId = base.Item.Id);
            SELECT 0
            """, ("@t", tenantId), ("@pt", "pt-" + marker), ("@cause", RejectSiteRequestCommandHandler.CauseTitle));
        await CleanupAsync(tenantId, marker, hall, topic);
    }

    private static async Task<Result> ApproveAsync(Tenant tenant, ISender sender, long id, long payType)
    {
        await using var uow = NewUow(tenant);
        return await new ApproveSiteRequestCommandHandler(uow, sender, new AllowAll(), tenant, TimeProvider.System)
            .Handle(new ApproveSiteRequestCommand(id, payType, null, "TRK1"), default);
    }

    private static async Task<Result> RejectAsync(Tenant tenant, long id)
    {
        await using var uow = NewUow(tenant);
        return await new RejectSiteRequestCommandHandler(uow, tenant, new AllowAll()).Handle(new RejectSiteRequestCommand(id, "عکس خوانا نیست"), default);
    }

    [Fact]
    public async Task Two_people_approving_one_receipt_record_one_payment()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Receipt);
        try
        {
            var (id, _, payType) = await ReceiptRequestAsync(tenant, tenantId, marker, topic, hall, "09125552001");
            var payments = new CountingPayments(true);
            var results = await Task.WhenAll(ApproveAsync(tenant, payments, id, payType), ApproveAsync(tenant, payments, id, payType));

            Assert.Equal(1, results.Count(x => x.Success));
            Assert.Equal(1, payments.Calls);
            Assert.Equal((byte)BookingRequestStatus.Confirmed, await ScalarAsync<byte>("SELECT Status FROM base.BookingRequest WHERE Id = @r", ("@r", id)));
            Assert.False((await RejectAsync(tenant, id)).Success); // already handled
        }
        finally { await CleanupRequestsAsync(tenantId, marker, hall, topic); }
    }

    [Fact]
    public async Task A_failed_payment_puts_the_request_back_for_another_try()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Receipt);
        try
        {
            var (id, _, payType) = await ReceiptRequestAsync(tenant, tenantId, marker, topic, hall, "09125552002");
            Assert.False((await ApproveAsync(tenant, new CountingPayments(false), id, payType)).Success);
            Assert.Equal((byte)BookingRequestStatus.PendingReview, await ScalarAsync<byte>("SELECT Status FROM base.BookingRequest WHERE Id = @r", ("@r", id)));
            Assert.True((await ApproveAsync(tenant, new CountingPayments(true), id, payType)).Success);
        }
        finally { await CleanupRequestsAsync(tenantId, marker, hall, topic); }
    }

    [Fact]
    public async Task Refusing_a_receipt_cancels_the_appointment_with_its_own_cause_and_drops_the_new_family()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Receipt);
        try
        {
            var (id, scheduleId, payType) = await ReceiptRequestAsync(tenant, tenantId, marker, topic, hall, "09125552003");
            Assert.True((await RejectAsync(tenant, id)).Success);

            Assert.Equal((byte)BookingRequestStatus.Rejected, await ScalarAsync<byte>("SELECT Status FROM base.BookingRequest WHERE Id = @r", ("@r", id)));
            Assert.True(await ScalarAsync<bool>("SELECT IsCanceled FROM base.Schedule WHERE Id = @s", ("@s", scheduleId)));
            Assert.Equal(RejectSiteRequestCommandHandler.CauseTitle, await ScalarAsync<string>(
                "SELECT i.Title FROM base.Schedule s JOIN base.Item i ON i.Id = s.CancelCauseId WHERE s.Id = @s", ("@s", scheduleId)));
            Assert.Equal(0, await ScalarAsync<int>("SELECT COUNT(*) FROM base.Family WHERE Deleted = 0 AND Title LIKE '%' + @m + '%'", ("@m", marker)));
            // The same time is free for someone else again, and the same request cannot be approved or rejected twice.
            Assert.False((await RejectAsync(tenant, id)).Success);
            Assert.False((await ApproveAsync(tenant, new CountingPayments(true), id, payType)).Success);
        }
        finally { await CleanupRequestsAsync(tenantId, marker, hall, topic); }
    }

    private sealed class FakeSms(bool succeed) : ISmsSender
    {
        public readonly List<(string To, string Text)> Sent = [];
        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            if (!succeed)
                return Task.FromResult(Result<SendSmsResult>.Failed("gateway down"));
            Sent.Add((receiver, text));
            return Task.FromResult(Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = "m", Cost = 1 }));
        }
        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct) => throw new InvalidOperationException();
    }

    private static async Task<Result<bool>> DeliverAsync(Tenant tenant, ISmsSender sms, long id, DateTimeOffset? now = null)
    {
        await using var uow = NewUow(tenant);
        return await new DeliverSiteSmsCommandHandler(uow, sms, now is null ? TimeProvider.System : new FixedClock(now.Value), NullLogger<DeliverSiteSmsCommandHandler>.Instance)
            .Handle(new DeliverSiteSmsCommand(id), default);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task A_receipt_booking_stages_a_message_for_the_customer_and_the_staff_and_a_failing_gateway_changes_nothing_else()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var (tenant, tenantId, marker, topic, hall) = await SetupAsync(SitePaymentMode.Receipt);
        try
        {
            await ScalarAsync<int>("UPDATE base.SiteProfile SET StaffSmsNumbers = N'09120000009' WHERE TenantId = @t; SELECT 0", ("@t", tenantId));
            var (id, _, payType) = await ReceiptRequestAsync(tenant, tenantId, marker, topic, hall, "09125553001");

            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.SiteSmsOutbox WHERE BookingRequestId = @r AND Kind = 'receipt-received' AND Mobile = '09125553001'", ("@r", id)));
            Assert.Equal(1, await ScalarAsync<int>("SELECT COUNT(*) FROM base.SiteSmsOutbox WHERE BookingRequestId = @r AND Kind = 'new-request' AND Mobile = '09120000009'", ("@r", id)));
            var customerRow = await ScalarAsync<long>("SELECT Id FROM base.SiteSmsOutbox WHERE BookingRequestId = @r AND Kind = 'receipt-received'", ("@r", id));
            var text = await ScalarAsync<string>("SELECT [Text] FROM base.SiteSmsOutbox WHERE Id = @i", ("@i", customerRow));
            Assert.DoesNotContain("{{", text);
            Assert.Contains("1410/12/28", text);

            // A broken SMS gateway: the row stays, the count goes up, and nothing is thrown at anyone.
            var failing = new FakeSms(false);
            var failed = await DeliverAsync(tenant, failing, customerRow);
            Assert.True(failed.Success);
            Assert.False(failed.Data);
            Assert.Equal(1, await ScalarAsync<int>("SELECT Attempts FROM base.SiteSmsOutbox WHERE Id = @i", ("@i", customerRow)));
            // Too early for the next try: nothing is sent.
            var okSms = new FakeSms(true);
            Assert.False((await DeliverAsync(tenant, okSms, customerRow)).Data);
            Assert.Empty(okSms.Sent);
            // Later it goes out once, and never again.
            Assert.True((await DeliverAsync(tenant, okSms, customerRow, DateTimeOffset.UtcNow.AddMinutes(5))).Data);
            Assert.False((await DeliverAsync(tenant, okSms, customerRow, DateTimeOffset.UtcNow.AddMinutes(10))).Data);
            Assert.Single(okSms.Sent);
            Assert.Equal("09125553001", okSms.Sent[0].To);

            // Refusing the receipt tells the customer, with the reason typed by staff.
            Assert.True((await RejectAsync(tenant, id)).Success);
            var rejectedText = await ScalarAsync<string>("SELECT [Text] FROM base.SiteSmsOutbox WHERE BookingRequestId = @r AND Kind = 'rejected'", ("@r", id));
            Assert.Contains("عکس خوانا نیست", rejectedText);
        }
        finally
        {
            await ScalarAsync<int>("UPDATE base.SiteProfile SET StaffSmsNumbers = NULL WHERE TenantId = @t; SELECT 0", ("@t", tenantId));
            await CleanupRequestsAsync(tenantId, marker, hall, topic);
        }
    }
}
