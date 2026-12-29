using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Finance.Commands;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Transactions.Commands.DeletePayment;
using Studio.Application.Features.Transactions.Queries.GetPaymentBreakdown;
using Studio.Application.Features.Transactions.Queries.GetPayments;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Payments list with received payments and refunds against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c> with a
/// login that may create databases). Creates and drops its own database.
/// </summary>
public class PaymentListIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Tenant = 1;

    private sealed class Tenancy : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = Tenant };
    }

    private sealed class Admin : ICurrentUserService
    {
        public long UserId => 1;
        public long UserRoleId => 1;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("admin");
    }

    private sealed class NoNotifications : IScheduleNotifications
    {
        public Task<IReadOnlyList<ScheduleNotificationSnapshot>> CaptureSchedulesAsync(IReadOnlyCollection<long> scheduleIds, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ScheduleNotificationSnapshot>>([]);
        public Task StageAsync(IReadOnlyList<ScheduleNotificationSnapshot> before,
            IReadOnlyList<ScheduleNotificationSnapshot> after, Guid operationId, CancellationToken ct) => Task.CompletedTask;
        public void DiscardOperation(Guid operationId) { }
    }

    private sealed record Seeded(long FamilyA, long FamilyB, long Bank, long Card);

    [Fact]
    public async Task List_filters_totals_and_refund_operations()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString)
        {
            InitialCatalog = "StudioPayList_" + Guid.NewGuid().ToString("N")[..8]
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection).Options;
        StudioDbContext Context() => new(options, new Admin(), new Tenancy());
        static StudioUnitOfWork Uow(StudioDbContext c) => new(c, NullLogger<StudioUnitOfWork>.Instance);

        await using var admin = Context();
        try
        {
            await admin.Database.MigrateAsync();
            var seed = await Seed(admin);

            async Task<PaymentListDto> List(PaymentListType? type, long? family = null, long? payType = null,
                string from = null, string to = null, int page = 0, int size = 50, string search = null)
            {
                await using var c = Context();
                return await new GetPaymentsQueryHandler(Uow(c), new Tenancy()).Handle(new GetPaymentsQuery
                {
                    Type = type, FamilyId = family, PayTypeId = payType, FromDate = from, ToDate = to,
                    PageIndex = page, PageSize = size, SearchText = search
                }, default);
            }

            long refundId;
            await using (var c = Context())
            {
                var done = await new RefundCreditCommandHandler(Uow(c), new Tenancy(), new Admin()).Handle(new RefundCreditCommand
                {
                    FamilyId = seed.FamilyA, Amount = 300, Date = "1405/09/20", Time = "12:00", CashBankId = seed.Bank, Reason = "test"
                }, default);
                Assert.True(done.Success, done.Message);
                refundId = done.Data;
            }

            var all = await List(PaymentListType.All);
            Assert.Equal((3, 1500m, 300m, 1200m), (all.TotalCount, all.TotalReceived, all.TotalRefunded, all.TotalNet));
            var row = all.Items.Single(x => x.Id == refundId);
            Assert.Equal(("Refund", -300m, (string)null, false), (row.Kind, row.SignedAmount, row.PayType, row.IsVoided));

            var received = await List(PaymentListType.Received);
            Assert.Equal((2, 1500m, 0m), (received.TotalCount, received.TotalReceived, received.TotalRefunded));
            var legacy = await List(null); // no type = the original content
            Assert.Equal((2, 0m), (legacy.TotalCount, legacy.TotalRefunded));
            var refunds = await List(PaymentListType.Refund);
            Assert.Equal((1, 0m, 300m, -300m), (refunds.TotalCount, refunds.TotalReceived, refunds.TotalRefunded, refunds.TotalNet));

            // Existing filters combine with the type; totals ignore paging.
            Assert.Equal(0, (await List(PaymentListType.Refund, family: seed.FamilyB)).TotalCount);
            Assert.Equal(1, (await List(PaymentListType.All, family: seed.FamilyB)).TotalCount);
            Assert.Equal(0, (await List(PaymentListType.Refund, payType: seed.Card)).TotalCount);
            Assert.Equal((1, 0m), ((await List(PaymentListType.All, payType: seed.Card)).TotalCount, (await List(PaymentListType.All, payType: seed.Card)).TotalRefunded));
            var dated = await List(PaymentListType.All, from: "1405/09/15", to: "1405/09/30");
            Assert.Equal((2, 500m, 300m), (dated.TotalCount, dated.TotalReceived, dated.TotalRefunded));
            Assert.Equal(2, (await List(PaymentListType.All, search: "الف")).TotalCount);
            var paged = await List(PaymentListType.All, page: 1, size: 2);
            Assert.Equal((1, 3, 1500m, 300m), (paged.Items.Count(), paged.TotalCount, paged.TotalReceived, paged.TotalRefunded));

            // Refund details list the receipt the money came from.
            await using (var c = Context())
            {
                var details = await new GetPaymentBreakdownQueryHandler(Uow(c)).Handle(new GetPaymentBreakdownQuery(refundId), default);
                Assert.True(details.Success, details.Message);
                Assert.True(details.Data.IsRefund);
                Assert.Equal(300m, details.Data.Price);
                Assert.Equal(300m, details.Data.Sources.Sum(x => x.Amount));
            }

            // Rows voided while manual void still existed: the refund and its reversal stay, both marked, and net to zero.
            await using (var c = Context())
            {
                var refund = await c.Set<Transaction>().SingleAsync(x => x.Id == refundId);
                refund.IsVoided = true;
                refund.VoidReason = "test";
                c.Add(new Transaction
                {
                    TenantId = Tenant, CreatedById = 1, FamilyId = refund.FamilyId, PayRegard = refund.PayRegard, BedPrice = -refund.BedPrice,
                    Date = refund.Date, MiladiDate = refund.MiladiDate, CashBankId = refund.CashBankId, PriceUnit = refund.PriceUnit,
                    IsVoided = true, VoidReason = "test", VoidOf = refund
                });
                c.RemoveRange(await c.Set<PaymentAllocation>().Where(x => x.RefundTransactionId == refundId).ToListAsync());
                await c.SaveChangesAsync();
            }
            var afterVoid = await List(PaymentListType.Refund);
            Assert.Equal((2, 0m), (afterVoid.TotalCount, afterVoid.TotalRefunded));
            Assert.True(afterVoid.Items.All(x => x.IsVoided && x.Kind == "Refund"));
            Assert.Equal(300m, afterVoid.Items.Single(x => x.IsReversal).SignedAmount);

            // Delete of a second refund: it leaves the list and the credit can be refunded again.
            long secondId;
            await using (var c = Context())
            {
                var done = await new RefundCreditCommandHandler(Uow(c), new Tenancy(), new Admin()).Handle(new RefundCreditCommand
                {
                    FamilyId = seed.FamilyA, Amount = 1000, Date = "1405/09/21", Time = "12:00", CashBankId = seed.Bank, Reason = "test"
                }, default);
                Assert.True(done.Success, done.Message);
                secondId = done.Data;
            }
            await using (var c = Context())
            {
                var deleted = await new DeletePaymentCommandHandler(Uow(c), new Admin(), new Tenancy(), new NoNotifications())
                    .Handle(new DeletePaymentCommand(secondId), default);
                Assert.True(deleted.Success, deleted.Message);
            }
            Assert.DoesNotContain((await List(PaymentListType.All)).Items, x => x.Id == secondId);
            Assert.Equal(0m, (await List(PaymentListType.All)).TotalRefunded);
        }
        finally
        {
            await admin.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<Seeded> Seed(StudioDbContext ctx)
    {
        Person P(string first, string mobile) => new() { TenantId = Tenant, CreatedById = 1, FirstName = first, LastName = "تست", Mobile = mobile, Gender = Gender.Male };
        var father1 = P("علی", "09120000001");
        var father2 = P("رضا", "09120000002");
        ctx.AddRange(father1, father2);
        await ctx.SaveChangesAsync();

        Family F(string title, Person father) => new() { TenantId = Tenant, CreatedById = 1, Title = title, Active = true, Address = "x", FatherId = father.Id };
        var a = F("خانواده الف", father1);
        var b = F("خانواده ب", father2);
        ctx.AddRange(a, b);

        Item NewItem(string title, Categories category) => new(title) { TenantId = Tenant, CreatedById = 1, CategoryId = (short)category, Active = true };
        var bank = NewItem("صندوق", Categories.FundAndBank);
        var card = NewItem("کارت", Categories.PayType);
        ctx.AddRange(bank, card);
        await ctx.SaveChangesAsync();

        Transaction Receipt(Family f, decimal amount, string date, long? payType) => new()
        {
            TenantId = Tenant, CreatedById = 1, FamilyId = f.Id, PayRegard = PayRegards.CustomerPay, BesPrice = amount,
            Date = date, MiladiDate = DateTime.Parse("2026-12-01"), PayTypeId = payType, CashBankId = bank.Id, PriceUnit = "IRT"
        };
        ctx.AddRange(Receipt(a, 1000, "1405/09/10", card.Id), Receipt(b, 500, "1405/09/18", null));
        await ctx.SaveChangesAsync();

        return new Seeded(a.Id, b.Id, bank.Id, card.Id);
    }
}
