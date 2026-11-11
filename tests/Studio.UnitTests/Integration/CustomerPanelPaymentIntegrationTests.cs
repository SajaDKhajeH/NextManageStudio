using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Models.Payments;
using Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;
using Studio.Domain.Events;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.PG;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// APP-300: a customer-panel online payment (no short link) that the gateway confirms must reach the ledger.
/// Opt-in (<c>STUDIO_INTEGRATION_DB</c>); needs a tenant with a <c>PaymentGatewayName</c> setting and a family.
/// Real callback handler, fake gateway (no network), no-op event dispatcher (no SMS); deletes its rows afterwards.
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

    private sealed class ApprovingGateway : IPaymentGateway, IPaymentGatewaySelector
    {
        public IPaymentGateway GetGateway(string name) => this;
        public Task<Result<PGResponseData>> BeginAsync(PGBeginRequest p, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result<PGVerifyResponseData>> VerifyAsync(PGVerifyRequest p, CancellationToken ct)
            => Task.FromResult(Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
            {
                FinalSuccess = true,
                RefId = "APP300-TEST-REF",
                Code = "0"
            }));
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

    [Fact]
    public async Task Verified_customer_panel_payment_is_credited_to_the_family()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var candidate = (string?)await SqlAsync("""
            SELECT TOP 1 CONCAT(f.TenantId, '|', f.Id)
            FROM base.Family f
            WHERE f.Deleted = 0
              AND EXISTS (SELECT 1 FROM base.Setting s WHERE s.TenantId = f.TenantId AND s.[Key] = 'PaymentGatewayName')
            ORDER BY f.Id DESC
            """);
        Assert.False(string.IsNullOrEmpty(candidate), "integration DB needs a family in a tenant with a PaymentGatewayName setting");
        var tenantId = int.Parse(candidate!.Split('|')[0]);
        var familyId = long.Parse(candidate.Split('|')[1]);

        var guid = Guid.NewGuid();
        var onlinePaymentId = Convert.ToInt64(await SqlAsync("""
            INSERT INTO base.OnlinePayment (Guid, FamilyId, Price, ClientPlatform, IsToman, ClientJsonInfo, Description,
                                            Authority, VerifySuccess, VerifiedSuccess, CreationTime, CreatedById)
            VALUES (@guid, @family, 4321, 1, 0, N'{}', N'APP-300 integration test', 'A-APP300-TEST', 0, 0, SYSDATETIME(),
                    (SELECT TOP 1 Id FROM base.Person ORDER BY Id));
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """, ("@guid", guid), ("@family", familyId)));
        try
        {
            var tenant = new Tenant(tenantId);
            await using var db = new StudioDbContext(
                new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
                TestStudioDbContext.NoUserService, tenant);
            var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
            var gateway = new ApprovingGateway();
            var handler = new OnlinePaymentSetResultCommandHandler(new NoEvents(), tenant, gateway, uow);

            var result = await handler.Handle(new OnlinePaymentSetResultCommand { Transaction = guid.ToString() }, default);

            Assert.True(result.Success, result.Message);
            Assert.True(result.Data.Success, result.Data.Message);
            Assert.Equal(1, (int)(await SqlAsync(
                "SELECT COUNT(*) FROM base.[Transaction] WHERE OnlinePaymentId = @id AND FamilyId = @family AND BesPrice = 4321 AND PayRegard = 0 AND ScheduleId IS NULL AND Deleted = 0",
                ("@id", onlinePaymentId), ("@family", familyId)))!);
        }
        finally
        {
            await SqlAsync("DELETE FROM base.[Transaction] WHERE OnlinePaymentId = @id; DELETE FROM base.OnlinePayment WHERE Id = @id;",
                ("@id", onlinePaymentId));
        }
    }
}
