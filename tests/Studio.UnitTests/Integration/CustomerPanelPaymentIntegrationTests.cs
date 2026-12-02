using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Models.Payments;
using Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Events;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.PG;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// APP-300 / APP-301: the online-payment callback against a real SQL Server. Opt-in (<c>STUDIO_INTEGRATION_DB</c>);
/// needs a family in a tenant with a <c>PaymentGatewayName</c> setting. Real callback handler, fake gateway (no network),
/// no-op event dispatcher (no SMS); every test deletes the rows it created.
/// </summary>
public class CustomerPanelPaymentIntegrationTests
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

    /// <summary>Approves every verify, like Zarinpal does for an already-verified payment (code 101).</summary>
    private sealed class ApprovingGateway(TimeSpan delay) : IPaymentGateway, IPaymentGatewaySelector
    {
        private int _verifyCalls;
        public int VerifyCalls => _verifyCalls;

        public IPaymentGateway GetGateway(string name) => this;
        public Task<Result<PGResponseData>> BeginAsync(PGBeginRequest p, CancellationToken ct) => throw new NotSupportedException();

        public async Task<Result<PGVerifyResponseData>> VerifyAsync(PGVerifyRequest p, CancellationToken ct)
        {
            Interlocked.Increment(ref _verifyCalls);
            await Task.Delay(delay, ct); // a real gateway round-trip: keeps concurrent callbacks overlapping
            return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
            {
                FinalSuccess = true,
                RefId = "APP300-TEST-REF",
                Code = "0"
            });
        }
    }

    private static async Task<object?> SqlAsync(string sql, params (string Name, object Value)[] args)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in args) command.Parameters.AddWithValue(name, value);
        return await command.ExecuteScalarAsync();
    }

    private static async Task<(int TenantId, long FamilyId)> FindFamilyAsync()
    {
        var candidate = (string?)await SqlAsync("""
            SELECT TOP 1 CONCAT(f.TenantId, '|', f.Id)
            FROM base.Family f
            WHERE f.Deleted = 0
              AND EXISTS (SELECT 1 FROM base.Setting s WHERE s.TenantId = f.TenantId AND s.[Key] = 'PaymentGatewayName')
            ORDER BY f.Id DESC
            """);
        Assert.False(string.IsNullOrEmpty(candidate), "integration DB needs a family in a tenant with a PaymentGatewayName setting");
        var parts = candidate!.Split('|');
        return (int.Parse(parts[0]), long.Parse(parts[1]));
    }

    /// <summary>Customer-panel payment (no short link). <paramref name="alreadyVerified"/> = verified at the gateway but never credited.</summary>
    private static async Task<long> InsertOnlinePaymentAsync(Guid guid, long familyId, bool alreadyVerified) =>
        Convert.ToInt64(await SqlAsync("""
            INSERT INTO base.OnlinePayment (Guid, FamilyId, Price, ClientPlatform, IsToman, ClientJsonInfo, Description,
                                            Authority, VerifySuccess, VerifyTime, VerifiedSuccess, VerifiedTime, VerifiedRefId,
                                            CreationTime, CreatedById, TenantId)
            VALUES (@guid, @family, 4321, 1, 0, N'{}', N'APP-300/301 integration test', 'A-APP300-TEST',
                    @verified, CASE WHEN @verified = 1 THEN SYSDATETIME() END,
                    @verified, CASE WHEN @verified = 1 THEN SYSDATETIME() END, CASE WHEN @verified = 1 THEN 'APP300-TEST-REF' END,
                    SYSDATETIME(), (SELECT TOP 1 Id FROM base.Person ORDER BY Id), (SELECT TenantId FROM base.Family WHERE Id = @family));
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """, ("@guid", guid), ("@family", familyId), ("@verified", alreadyVerified)));

    private static Task CleanupAsync(long onlinePaymentId) =>
        SqlAsync("DELETE FROM base.[Transaction] WHERE OnlinePaymentId = @id; DELETE FROM base.OnlinePayment WHERE Id = @id;",
            ("@id", onlinePaymentId));

    /// <summary>One request: its own DbContext / unit of work / handler, like a real HTTP request scope.</summary>
    private static async Task<Result<OnlinePaymentSetResultDto>> CallbackAsync(int tenantId, Guid guid, ApprovingGateway gateway)
    {
        var tenant = new Tenant(tenantId);
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, tenant);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var handler = new OnlinePaymentSetResultCommandHandler(new NoEvents(), tenant, gateway, uow,
            NullLogger<OnlinePaymentSetResultCommandHandler>.Instance, new ScheduleNotifications(uow));
        return await handler.Handle(new OnlinePaymentSetResultCommand { Transaction = guid.ToString() }, default);
    }

    private static async Task<int> LedgerRowsAsync(long onlinePaymentId, long familyId) =>
        (int)(await SqlAsync(
            "SELECT COUNT(*) FROM base.[Transaction] WHERE OnlinePaymentId = @id AND FamilyId = @family AND BesPrice = 4321 AND PayRegard = 0 AND ScheduleId IS NULL",
            ("@id", onlinePaymentId), ("@family", familyId)))!;

    [Fact]
    public async Task Verified_customer_panel_payment_is_credited_to_the_family()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var (tenantId, familyId) = await FindFamilyAsync();
        var guid = Guid.NewGuid();
        var onlinePaymentId = await InsertOnlinePaymentAsync(guid, familyId, alreadyVerified: false);
        try
        {
            var result = await CallbackAsync(tenantId, guid, new ApprovingGateway(TimeSpan.Zero));

            Assert.True(result.Success, result.Message);
            Assert.True(result.Data.Success, result.Data.Message);
            Assert.Equal(1, await LedgerRowsAsync(onlinePaymentId, familyId));
        }
        finally
        {
            await CleanupAsync(onlinePaymentId);
        }
    }

    [Fact]
    public async Task Concurrent_callbacks_for_one_payment_credit_it_exactly_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var (tenantId, familyId) = await FindFamilyAsync();
        var guid = Guid.NewGuid();
        var onlinePaymentId = await InsertOnlinePaymentAsync(guid, familyId, alreadyVerified: false);
        try
        {
            var gateway = new ApprovingGateway(TimeSpan.FromMilliseconds(300));

            var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => CallbackAsync(tenantId, guid, gateway))));

            Assert.All(results, r => Assert.True(r.Success && r.Data.Success, r.Message ?? r.Data?.Message));
            Assert.Equal(1, await LedgerRowsAsync(onlinePaymentId, familyId));
            Assert.Equal(1, gateway.VerifyCalls); // later callbacks see the committed outcome under the lock
        }
        finally
        {
            await CleanupAsync(onlinePaymentId);
        }
    }

    [Fact]
    public async Task Callback_on_another_tenant_cannot_find_or_touch_the_payment()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var (tenantId, familyId) = await FindFamilyAsync();
        var guid = Guid.NewGuid();
        var onlinePaymentId = await InsertOnlinePaymentAsync(guid, familyId, alreadyVerified: false);
        try
        {
            var gateway = new ApprovingGateway(TimeSpan.Zero);

            var result = await CallbackAsync(tenantId + 1000, guid, gateway); // SEC-D03: foreign tenant host

            Assert.Equal(ErrorType.NotFound, result.ErrorType);
            Assert.Equal(0, gateway.VerifyCalls);
            Assert.Equal(0, await LedgerRowsAsync(onlinePaymentId, familyId));
            Assert.Equal(0, Convert.ToInt32(await SqlAsync(
                "SELECT COUNT(*) FROM base.OnlinePayment WHERE Id = @id AND (VerifyTime IS NOT NULL OR VerifySuccess = 1)",
                ("@id", onlinePaymentId))));
        }
        finally
        {
            await CleanupAsync(onlinePaymentId);
        }
    }

    [Fact]
    public async Task Verified_but_uncredited_payment_is_credited_once_on_the_next_callback()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var (tenantId, familyId) = await FindFamilyAsync();
        var guid = Guid.NewGuid();
        var onlinePaymentId = await InsertOnlinePaymentAsync(guid, familyId, alreadyVerified: true);
        try
        {
            var gateway = new ApprovingGateway(TimeSpan.Zero);

            var first = await CallbackAsync(tenantId, guid, gateway);
            var second = await CallbackAsync(tenantId, guid, gateway);

            Assert.True(first.Success && first.Data.Success, first.Message);
            Assert.True(second.Success && second.Data.Success, second.Message);
            Assert.Equal(1, await LedgerRowsAsync(onlinePaymentId, familyId));
            Assert.Equal(0, gateway.VerifyCalls); // already verified: no second gateway confirm needed
        }
        finally
        {
            await CleanupAsync(onlinePaymentId);
        }
    }
}
