using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.MoneyUnit;
using Studio.Domain.Entities;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The money unit of a studio on a real SQL Server (<c>STUDIO_INTEGRATION_DB</c>, a migrated database): one row in every table
/// with amounts, for the changed studio and for a neighbour. Everything happens in one transaction that is rolled back.
/// </summary>
public class MoneyUnitIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const string LinkJson = """{"ScheduleId":null,"ProjectId":7,"FamilyId":1,"PersonId":1,"Price":1000,"IsToman":true,"Allocation":null}""";

    [Fact]
    public async Task The_unit_alone_changes_no_number_and_the_key_converts_every_amount_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var money = new MoneyUnitChanges(uow, new MoneyUnitStore(db), new NoAlertSignal());
        await using var outer = await uow.BeginTransactionAsync(default);

        var studio = await CreateAsync(uow);
        var neighbour = await CreateAsync(uow);
        foreach (var id in new[] { studio, neighbour })
            await SeedAsync(db, id);

        async Task SetAsync(bool toToman)
        {
            db.ChangeTracker.Clear();
            Assert.True(await money.SetUnitAsync(studio, toToman, "root", default));
            Assert.True((await uow.SaveChangesAsync(default)).Success);
        }
        async Task<MoneyConversionDto> PreviewAsync(bool toToman)
        {
            db.ChangeTracker.Clear();
            return (await money.PreviewAsync(studio, toToman, default)).Data;
        }
        async Task<Result<MoneyConversionDto>> ConvertAsync(bool toToman)
        {
            db.ChangeTracker.Clear();
            return await new ConvertMoneyCommandHandler(uow, money, NullLogger<ConvertMoneyCommandHandler>.Instance).Handle(new(studio, toToman, "root"), default);
        }

        // 1. The unit alone: every number stays, only the marks move; what was sent to a customer or the bank is left alone.
        await SetAsync(false);
        await AssertAmountsAsync(db, studio, 1000);
        foreach (var table in MoneyUnitStore.Tables.Where(x => x.Flag is not null))
            Assert.Equal(table.AlwaysOwnUnit, await ScalarAsync(db, table, table.Flag!, studio));
        Assert.Equal("IRR", await ScalarAsync(db, MoneyUnitStore.Tables.Single(x => x.Entity == typeof(Transaction)), "PriceUnit", studio));
        await AssertRulesAsync(db, studio, isToman: false, perPhoto: 18000, tier: 12000, clip: 600000, limit: 5000000);
        Assert.Equal(LinkJson, await LinkAsync(db, studio));
        Assert.Equal("200000", await DepositAsync(db, studio));
        Assert.False(await db.Set<UserSession>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == studio && x.RevokedUtc == null));
        Assert.True(await db.Set<UserSession>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == neighbour && x.RevokedUtc == null));

        // 2. The key: every kind is listed with its count, then multiplied, the link included.
        var preview = await PreviewAsync(false);
        Assert.Null(preview.Refusal);
        Assert.Equal(MoneyUnitStore.Tables.Count(x => x.Title is not null) + 3, preview.Items.Count);
        Assert.All(preview.Items, x => Assert.Equal(x.Title == "نرخ‌های حقوق پرسنل" ? 2 : x.Title == "سقف تخفیف کاربران" ? preview.Items.Single(y => y.Title == x.Title).Count : 1, x.Count));
        var converted = await ConvertAsync(false);
        Assert.True(converted.Success, converted.Message);
        await AssertAmountsAsync(db, studio, 10000);
        await AssertRulesAsync(db, studio, isToman: false, perPhoto: 180000, tier: 120000, clip: 6000000, limit: 50000000);
        Assert.Equal(LinkJson.Replace("1000,\"IsToman\":true", "10000,\"IsToman\":false"), await LinkAsync(db, studio));
        Assert.Equal("2000000", await DepositAsync(db, studio));

        // 3. Never twice.
        Assert.Equal(ErrorType.Conflict, (await ConvertAsync(false)).ErrorType);
        await AssertAmountsAsync(db, studio, 10000);

        // 4. Unit and amounts together, back to exactly what was typed.
        Assert.True((await ConvertAsync(true)).Success);
        await AssertAmountsAsync(db, studio, 1000);
        await AssertRulesAsync(db, studio, isToman: true, perPhoto: 18000, tier: 12000, clip: 600000, limit: 5000000);
        Assert.Equal(LinkJson, await LinkAsync(db, studio));

        // 5. A cheque edited after a change of the unit: refused, named, nothing converted.
        await SetAsync(false);
        await db.Database.ExecuteSqlRawAsync("UPDATE base.Cheque SET Amount = 1010 WHERE TenantId = {0}", studio);
        Assert.Contains("چک‌ها", (await PreviewAsync(false)).Refusal);
        Assert.Equal(ErrorType.Conflict, (await ConvertAsync(false)).ErrorType);
        await db.Database.ExecuteSqlRawAsync("UPDATE base.Cheque SET Amount = 1000 WHERE TenantId = {0}", studio);
        await AssertAmountsAsync(db, studio, 1000);
        Assert.Null((await PreviewAsync(false)).Refusal);

        // 6. 1005 rial is no whole number of toman in a whole-number column.
        await SetAsync(true);
        await SetAsync(false);
        await SetAsync(true);
        await SetAsync(false);
        await db.Database.ExecuteSqlRawAsync("UPDATE base.Cheque SET Amount = 1005 WHERE TenantId = {0}", studio);
        Assert.Contains("چک‌ها (1 مورد)", (await PreviewAsync(true)).Refusal);

        await AssertAmountsAsync(db, neighbour, 1000);
        await AssertRulesAsync(db, neighbour, isToman: true, perPhoto: 18000, tier: 12000, clip: 600000, limit: 5000000);
        await outer.RollbackAsync();
    }

    private static async Task<int> CreateAsync(StudioUnitOfWork uow)
        => (await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
            new CreateTenantCommand("money", "09120000000", $"{Guid.NewGuid():N}"[..16] + ".test", "money", ""), default)).Data.TenantId;

    private static async Task SeedAsync(StudioDbContext db, int tenantId)
    {
        await db.Database.ExecuteSqlRawAsync("DELETE FROM base.SiteProfile WHERE TenantId = {0}", tenantId); // one per studio, made with it
        foreach (var table in MoneyUnitStore.Tables)
            await InsertAsync(db, table, tenantId);

        db.UseTenant(tenantId);
        db.Add(new ShortUrl($"{Guid.NewGuid():N}"[..8], "https://x.test", LinkJson, DateTime.UtcNow.AddDays(1), tenantId, ShortUrlTypes.Payment, null));
        db.Add(new StaffPayRule { TenantId = tenantId, RoleId = 1, EffectiveFrom = "1405/01/01", Method = StaffPayMethod.PerUnit, Rate = 18000, IsToman = true,
            TiersJson = """[{"above":500,"rate":12000}]""", ClipAmountsJson = """[{"clipTypeId":1,"amount":600000}]""" });
        db.Add(new StaffPayRule { TenantId = tenantId, RoleId = 2, EffectiveFrom = "1405/01/01", Method = StaffPayMethod.Percent, Rate = 5, IsToman = true,
            TiersJson = """[{"above":5000000,"rate":7}]""" });
        db.Add(new UserSession { TenantId = tenantId, Sid = Guid.NewGuid(), UserId = 1, UserRoleId = 1, RefreshKeyHash = $"{Guid.NewGuid():N}", RefreshTokenHash = "t",
            CreatedUtc = DateTime.UtcNow, LastSeenUtc = DateTime.UtcNow, IdleExpiresUtc = DateTime.UtcNow.AddDays(1), AbsoluteExpiresUtc = DateTime.UtcNow.AddDays(1) });
        var deposit = await db.Set<Setting>().IgnoreQueryFilters().SingleOrDefaultAsync(x => x.TenantId == tenantId && x.Key == "DefaultDepositAmount");
        if (deposit is null)
            db.Add(deposit = new Setting { TenantId = tenantId, Key = "DefaultDepositAmount" });
        deposit.Value = "200000";
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE base.UserSession NOCHECK CONSTRAINT ALL; ALTER TABLE base.StaffPayRule NOCHECK CONSTRAINT ALL;");
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    /// <summary>One row with 1000 in every amount and neutral values elsewhere; the rows it would point to do not exist, so the checks are off (until the rollback).</summary>
    private static async Task InsertAsync(StudioDbContext db, MoneyUnitStore.Table table, int tenantId)
    {
        var (name, column) = MoneyUnitStore.Names(db.Model, table);
        var set = new Dictionary<string, string>();
        foreach (var amount in table.Amounts)
            set[column(amount)] = "1000";
        if (table.Flag is not null) set[column(table.Flag)] = "1";
        if (table.Unit is not null) set[column(table.Unit)] = "'IRT'";
        if (table.Entity.Name == "LoyaltyLedgerEntry") set["[Type]"] = "1";
        set["[TenantId]"] = $"{tenantId}";

        var columns = await RowsAsync(db, $"""
            SELECT c.name, t.name FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
            WHERE c.object_id = OBJECT_ID('{name}') AND c.is_nullable = 0 AND c.is_identity = 0 AND c.is_computed = 0 AND c.default_object_id = 0 AND t.name NOT IN ('timestamp', 'rowversion')
            """);
        foreach (var other in columns)
            set.TryAdd($"[{other[0]}]", (string)other[1] switch
            {
                "uniqueidentifier" => "NEWID()",
                "nvarchar" or "varchar" or "nchar" or "char" => "LEFT(CONVERT(varchar(36), NEWID()), 1)",
                "datetime2" or "datetime" or "date" => "SYSUTCDATETIME()",
                "varbinary" or "binary" => "0x00",
                "time" => "'10:00'",
                _ => "0"
            });
        var sql =
            $"ALTER TABLE {name} NOCHECK CONSTRAINT ALL; INSERT INTO {name} ({string.Join(", ", set.Keys)}) VALUES ({string.Join(", ", set.Values)});";
        await db.Database.ExecuteSqlRawAsync(sql);
    }

    private static async Task AssertAmountsAsync(StudioDbContext db, int tenantId, decimal expected)
    {
        foreach (var table in MoneyUnitStore.Tables)
            foreach (var amount in table.Amounts)
                Assert.True(expected == System.Convert.ToDecimal(await ScalarAsync(db, table, amount, tenantId)), $"{table.Entity.Name}.{amount} should be {expected}");
    }

    private static async Task<object> ScalarAsync(StudioDbContext db, MoneyUnitStore.Table table, string path, int tenantId)
    {
        var (name, column) = MoneyUnitStore.Names(db.Model, table);
        return (await RowsAsync(db, $"SELECT TOP 1 {column(path)} FROM {name} WHERE TenantId = {tenantId} ORDER BY Id DESC"))[0][0];
    }

    private static async Task AssertRulesAsync(StudioDbContext db, int tenantId, bool isToman, decimal perPhoto, decimal tier, decimal clip, decimal limit)
    {
        var rules = await db.Set<StaffPayRule>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == tenantId).OrderBy(x => x.RoleId).ToListAsync();
        Assert.All(rules, x => Assert.Equal(isToman, x.IsToman));
        Assert.Equal((perPhoto, $$"""[{"above":500,"rate":{{tier:0}}}]""", $$"""[{"clipTypeId":1,"amount":{{clip:0}}}]"""), (rules[0].Rate, rules[0].TiersJson, rules[0].ClipAmountsJson));
        Assert.Equal((5m, $$"""[{"above":{{limit:0}},"rate":7}]"""), (rules[1].Rate, rules[1].TiersJson));
    }

    private static async Task<string> LinkAsync(StudioDbContext db, int tenantId)
        => (await db.Set<ShortUrl>().IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.TenantId == tenantId)).JsonData;

    private static async Task<string> DepositAsync(StudioDbContext db, int tenantId)
        => (await db.Set<Setting>().IgnoreQueryFilters().AsNoTracking().SingleAsync(x => x.TenantId == tenantId && x.Key == "DefaultDepositAmount")).Value;

    private static async Task<List<object[]>> RowsAsync(StudioDbContext db, string sql)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        command.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<object[]>();
        while (await reader.ReadAsync())
        {
            var row = new object[reader.FieldCount];
            reader.GetValues(row);
            rows.Add(row);
        }
        return rows;
    }
}
