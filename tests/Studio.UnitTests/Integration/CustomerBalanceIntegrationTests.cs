using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerBalances;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Customer debtors/creditors page against a real SQL Server (EF translation, grouping, idempotency, versioning).
/// Opt-in: runs only when <c>STUDIO_INTEGRATION_DB</c> holds a connection string whose login may create databases
/// (e.g. <c>Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true</c>). It creates and drops
/// its own throw-away database; the named database in the string is ignored.
/// </summary>
public class CustomerBalanceIntegrationTests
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

    private sealed class Sms : ISmsSender
    {
        public List<string> Sent { get; } = [];
        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            Sent.Add(receiver + "|" + text);
            return Task.FromResult(Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = "1", Cost = 1 }));
        }
        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
            => SendSmsAsync(tenantId, receiver, text, ct);
    }

    private static StudioUnitOfWork Open(string connection, out StudioDbContext context)
    {
        var options = new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection).Options;
        context = new StudioDbContext(options, new Admin(), new Tenancy());
        return new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);
    }

    [Fact]
    public async Task Page_end_to_end()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var db = "StudioCustBal_" + Guid.NewGuid().ToString("N")[..8];
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = db };
        var connection = builder.ConnectionString;
        await using (var seedUow = Open(connection, out var ctx))
        {
            try
            {
                await ctx.Database.MigrateAsync();
                await Seed(ctx);
                await Verify(connection);
            }
            finally
            {
                await ctx.Database.EnsureDeletedAsync();
            }
        }
    }

    private static async Task Seed(StudioDbContext ctx)
    {
        Person P(string first, string mobile, Gender g) => new() { TenantId = Tenant, CreatedById = 1, FirstName = first, LastName = "تست", Mobile = mobile, Gender = g };
        var f1Father = P("علی", "09120000001", Gender.Male);
        var f1Mother = P("زهرا", "09120000002", Gender.Female);
        var f2Father = P("رضا", "09120000003", Gender.Male);
        var f3Father = P("حسن", "09120000004", Gender.Male);
        ctx.AddRange(f1Father, f1Mother, f2Father, f3Father);
        await ctx.SaveChangesAsync();

        Family F(string title, Person father, Person mother = null) => new()
        {
            TenantId = Tenant, CreatedById = 1, Title = title, Active = true, Address = "x", FatherId = father.Id, MotherId = mother?.Id
        };
        var f1 = F("خانواده رضایی", f1Father, f1Mother);
        var f2 = F("خانواده کریمی", f2Father);
        var f3 = F("خانواده صالحی", f3Father);
        ctx.AddRange(f1, f2, f3);
        await ctx.SaveChangesAsync();

        var bank = new Item("صندوق") { TenantId = Tenant, CreatedById = 1, CategoryId = (short)Categories.FundAndBank, Active = true };
        ctx.Add(bank);
        await ctx.SaveChangesAsync();

        Transaction T(Family f, PayRegards regard, decimal bed, decimal bes, string date) => new()
        {
            TenantId = Tenant, CreatedById = 1, FamilyId = f.Id, PayRegard = regard, BedPrice = bed, BesPrice = bes,
            Date = date, MiladiDate = DateTime.Parse("2026-01-01").AddDays(int.Parse(date[^2..])), PriceUnit = "IRT"
        };
        ctx.AddRange(
            T(f1, PayRegards.InvoicePrice, 3_000_000, 0, "1405/01/05"),
            T(f1, PayRegards.CustomerPay, 0, 1_000_000, "1405/01/10"),
            T(f1, PayRegards.CustomerPay, 0, 200_000, "1405/01/09"),
            T(f2, PayRegards.CustomerPay, 0, 500_000, "1405/01/11"),
            T(f3, PayRegards.InvoicePrice, 100, 0, "1405/01/12"),
            T(f3, PayRegards.CustomerPay, 0, 100, "1405/01/13"));
        await ctx.SaveChangesAsync();
        _ = bank;
    }

    private static async Task Verify(string connection)
    {
        await using var uow = Open(connection, out _);
        var admin = new Admin();
        var tenancy = new Tenancy();
        var sms = new Sms();

        var list = (await new SearchCustomerBalancesQueryHandler(uow, tenancy, admin).Handle(new SearchCustomerBalancesQuery(), default)).Data;
        Assert.Equal(2, list.TotalCount); // the settled family is not listed
        Assert.Equal(1_800_000, list.Summary.DebtTotal);
        Assert.Equal(500_000, list.Summary.CreditTotal);
        Assert.Equal(["debtor", "creditor"], list.Items.Select(i => i.Status).ToArray());
        var debtor = list.Items[0];
        Assert.Equal(1_800_000, debtor.BalanceAmount);
        Assert.Equal(1_000_000, debtor.LastPaymentAmount); // amount of the SAME latest receipt
        Assert.Equal("1405/01/10", debtor.LastPaymentDate);
        Assert.Null(debtor.LastScheduleDate);

        var creditor = list.Items[1];
        Assert.Equal(500_000, creditor.RefundableAmount);
        Assert.True(creditor.CanRefund);

        var onlyCreditors = (await new SearchCustomerBalancesQueryHandler(uow, tenancy, admin)
            .Handle(new SearchCustomerBalancesQuery { Status = "creditor" }, default)).Data;
        Assert.Single(onlyCreditors.Items);
        var strict = (await new SearchCustomerBalancesQueryHandler(uow, tenancy, admin)
            .Handle(new SearchCustomerBalancesQuery { MinDebtExclusive = 1_800_000 }, default)).Data;
        Assert.Empty(strict.Items); // strictly greater
        var byPhone = (await new SearchCustomerBalancesQueryHandler(uow, tenancy, admin)
            .Handle(new SearchCustomerBalancesQuery { Search = "۰۹۱۲۰۰۰۰۰۰۲" }, default)).Data;
        Assert.Single(byPhone.Items);
        var byPayDate = (await new SearchCustomerBalancesQueryHandler(uow, tenancy, admin)
            .Handle(new SearchCustomerBalancesQuery { Sort = "lastPaymentAsc" }, default)).Data;
        Assert.Equal(2, byPayDate.Items.Count);

        var selected = (await new SelectCustomerBalancesQueryHandler(uow, admin).Handle(new SelectCustomerBalancesQuery(), default)).Data;
        Assert.Equal(2, selected.FamilyIds.Count);
        var customers = (await new SearchBalanceCustomersQueryHandler(uow, admin).Handle(new SearchBalanceCustomersQuery { Search = "کریمی" }, default)).Data;
        Assert.Single(customers.Items);
        var get = await new GetCustomerBalanceQueryHandler(uow, tenancy, admin).Handle(new GetCustomerBalanceQuery { FamilyId = creditor.FamilyId }, default);
        Assert.Equal(creditor.BalanceVersion, get.Data.Item.BalanceVersion);

        // ── refund: version, idempotent retry, key reuse, cap ──
        var bank = await uow.Items.Where(x => x.CategoryId == (short)Categories.FundAndBank).Select(x => x.Id).FirstAsync();
        var handler = new RefundCustomerBalanceCommandHandler(uow, tenancy, admin);
        RefundCustomerBalanceCommand Refund(decimal amount, string version, string id) => new()
        {
            FamilyId = creditor.FamilyId, Amount = amount, CashBankId = bank, Date = "1405/02/01", Time = "10:30",
            Reason = "برگشت اضافه‌پرداخت", ExpectedBalanceVersion = version, RequestId = id
        };
        var stale = await handler.Handle(Refund(100_000, "stale", "a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1a1"), default);
        Assert.False(stale.Success);
        Assert.True(stale.NoSideEffects);
        var tooMuch = await handler.Handle(Refund(600_000, creditor.BalanceVersion, "b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2b2"), default);
        Assert.False(tooMuch.Success);
        Assert.True(tooMuch.NoSideEffects);
        var first = await handler.Handle(Refund(200_000, creditor.BalanceVersion, "c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3"), default);
        Assert.True(first.Success, first.Message);
        var retry = await handler.Handle(Refund(200_000, creditor.BalanceVersion, "c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3"), default);
        Assert.True(retry.Success);
        Assert.Equal(first.Data.RefundId, retry.Data.RefundId); // identical retry: the original refund
        var changed = await handler.Handle(Refund(250_000, creditor.BalanceVersion, "c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3c3"), default);
        Assert.False(changed.Success); // same key, other payload
        Assert.Equal(1, await uow.Transactions.CountAsync(t => t.PayRegard == PayRegards.CreditRefund));
        var after = (await new GetCustomerBalanceQueryHandler(uow, tenancy, admin).Handle(new GetCustomerBalanceQuery { FamilyId = creditor.FamilyId }, default)).Data.Item;
        Assert.Equal(300_000, after.BalanceAmount);
        Assert.NotEqual(creditor.BalanceVersion, after.BalanceVersion);

        // ── debt SMS: only the debtor; creditor skipped; preview → send once ──
        var preview = await new PreviewDebtSmsCommandHandler(uow, tenancy, admin).Handle(new PreviewDebtSmsCommand
        {
            FamilyIds = list.Items.Select(i => i.FamilyId).ToList(),
            Template = "{{اسم مشتری}} عزیز، بدهی {{مبلغ بدهی}} {{واحد پول}}",
            SendToFather = true, SendToMother = true
        }, default);
        Assert.True(preview.Success, preview.Message);
        Assert.Equal(1, preview.Data.EligibleCustomerCount);
        Assert.Equal(2, preview.Data.RecipientCount); // father and mother
        Assert.Equal(1, preview.Data.SkippedCustomerCount);
        Assert.Empty(preview.Data.Issues);
        Assert.Contains("1,800,000", preview.Data.Samples[0].Text);

        var send = new SendDebtSmsCommandHandler(uow, tenancy, admin, sms, NullLogger<SendDebtSmsCommandHandler>.Instance);
        var sent = await send.Handle(new SendDebtSmsCommand { PreviewToken = preview.Data.PreviewToken }, default);
        Assert.True(sent.Success, sent.Message);
        Assert.Equal(2, sent.Data.QueuedCount);
        Assert.Equal(2, sms.Sent.Count);
        var again = await send.Handle(new SendDebtSmsCommand { PreviewToken = preview.Data.PreviewToken }, default);
        Assert.True(again.Success);
        Assert.Equal(sent.Data.BatchId, again.Data.BatchId);
        Assert.Equal(2, sms.Sent.Count); // no second delivery
        Assert.Equal(2, await uow.Notifications.CountAsync());

        // ── father ticked but has no number → mother is texted; a missing name is reported, not silently dropped ──
        var family = await uow.Families.Where(f => f.Id == debtor.FamilyId).Include(f => f.Father).Include(f => f.Mother).SingleAsync();
        family.Father.Mobile = "";
        family.Mother.FirstName = "";
        family.Mother.LastName = "";
        await uow.SaveChangesAsync(default);
        var fallback = await new PreviewDebtSmsCommandHandler(uow, tenancy, admin).Handle(new PreviewDebtSmsCommand
        {
            FamilyIds = [debtor.FamilyId], Template = "{{اسم مشتری}} {{مبلغ بدهی}}", SendToFather = true, SendToMother = false
        }, default);
        Assert.Equal(1, fallback.Data.RecipientCount);
        var report = await new PreviewDebtSmsCommandHandler(uow, tenancy, admin).Handle(new PreviewDebtSmsCommand
        {
            FamilyIds = [debtor.FamilyId], Template = "{{نام خانم}}", SendToFather = true, SendToMother = false
        }, default);
        Assert.True(report.Success, report.Message);
        Assert.Equal(0, report.Data.RecipientCount);
        Assert.Single(report.Data.Issues);
        Assert.Contains("نام خانم", report.Data.Issues[0].Reason);
    }
}