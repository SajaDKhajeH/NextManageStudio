using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.StaffPay;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Loyalty;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Entities.StaffWork;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IMoneyUnitStore"/>
/// <remarks>
/// Set-based SQL over the tables of <see cref="Tables"/>, with table and column names taken from the EF model. Removed rows are
/// included: they are history, and a restored one must fit the rest. Amounts inside JSON and text are changed in code.
/// Left as they were on purpose: free text and the before/after details of the audit logs, and fees of the gateway and of SMS.
/// </remarks>
public sealed class MoneyUnitStore(StudioDbContext db) : IMoneyUnitStore
{
    /// <summary>How long one statement may take; the default 30 seconds is short for years of transactions.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    /// <param name="Title">Null: a detail of the table above it, converted with it but not counted for itself.</param>
    /// <param name="Flag">Column that says in which unit the row is; such a row is converted by its own mark.</param>
    /// <param name="Unit">Text column with the same information (IRT/IRR), kept in step.</param>
    /// <param name="AlwaysOwnUnit">Not touched by a change of the unit: the amount was already sent to a customer or the bank.</param>
    internal sealed record Table(Type Entity, string Title, string[] Amounts, string Flag = null, string Unit = null, string Where = null, bool AlwaysOwnUnit = false);

    private const string OnlineTitle = "پرداخت‌های آنلاین";
    private const string LinksTitle = "لینک‌های پرداخت";
    private const string RatesTitle = "نرخ‌های حقوق پرسنل";
    private const string DepositTitle = "بیعانه‌ی پیش‌فرض";

    internal static readonly Table[] Tables =
    [
        new(typeof(Invoice), "فاکتورها", ["DiscountPrice", "SumDiscount", "SumPrice", "TaxPrice"]),
        new(typeof(InvoiceDetail), null, ["BuyPrice", "Price", "SumPrice"]),
        new(typeof(Transaction), "دریافت‌ها، پرداخت‌ها و بدهی‌ها", ["BedPrice", "BesPrice"], Unit: "PriceUnit"),
        new(typeof(PaymentAllocation), null, ["Amount"]),
        new(typeof(FinancialAuditLog), null, ["Amount"]),
        new(typeof(StaffEditField), null, ["FromAmount", "ToAmount"]),
        new(typeof(Cheque), "چک‌ها", ["Amount"]),
        new(typeof(Cost), "هزینه‌ها", ["Price"]),
        new(typeof(OnlinePayment), OnlineTitle, ["Price"], Flag: "IsToman", Unit: "PriceUnit", AlwaysOwnUnit: true),
        new(typeof(Schedule), "مبلغ نوبت‌ها", ["Cost"]),
        new(typeof(BookingRequest), "بیعانه‌ی درخواست‌های وب‌سایت", ["DepositAmount"]),
        new(typeof(Product), "قیمت محصول‌ها و خدمات", ["SalePrice", "BuyPriceInitialInventory"]),
        new(typeof(ProjectStaff), "دستمزدهای ثبت‌شده در پروژه‌ها", ["Fee.Amount"], Flag: "Fee.IsToman"),
        new(typeof(ProjectEquipment), "هزینه‌ی تجهیزات پروژه‌ها", ["Cost.Amount"], Flag: "Cost.IsToman"),
        new(typeof(StaffPaySalary), "حقوق ثابت پرسنل", ["Amount"], Flag: "IsToman"),
        new(typeof(StaffPayManualAmount), "مبلغ‌های دستی حقوق پرسنل", ["Amount"], Flag: "IsToman"),
        new(typeof(LoyaltySettings), "تنظیم‌های باشگاه مشتریان", ["MinAmount", "PointRatio", "PointValue"]),
        new(typeof(LoyaltyCampaign), "کمپین‌های باشگاه مشتریان", ["Budget", "MinAmount", "RewardCredit"]),
        new(typeof(LoyaltyAccount), "اعتبار مشتریان در باشگاه", ["CreditBalance"]),
        new(typeof(LoyaltyLedgerEntry), null, ["Value"], Where: "[Type] = 1"), // LoyaltyLedgerTypes.Credit; the rest are points and coupons
        new(typeof(SiteProfile), "بیعانه‌ی وب‌سایت", ["DepositAmount"]),
        new(typeof(AlertRule), "حداقل بدهی در قانون‌های هشدار", ["MinDebtAmount"]),
        new(typeof(Flow), "حداقل بیعانه در روندها", ["MinDeposit"]),
        new(typeof(User), "سقف تخفیف کاربران", ["MaxDiscountPriceAllow"])
    ];

    /// <summary>Decimal columns that are no amount of the studio. A new decimal column belongs here or in <see cref="Tables"/>; a test checks it.</summary>
    internal static readonly (Type Entity, string Property)[] NotConverted =
    [
        (typeof(Invoice), "DiscountPercent"), (typeof(DataPermission), "DiscountPercent"), (typeof(SurveyAnswer), "Score"),
        (typeof(Notification), "Cost"), (typeof(OnlinePayment), "Fee"),
        (typeof(StaffPayRule), "Rate") // converted in code: it may be a percent
    ];

    public Task<MoneyUnitChange> LastChangeAsync(int tenantId, CancellationToken ct)
        => db.Set<MoneyUnitChange>().IgnoreQueryFilters().Where(x => x.TenantId == tenantId).OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);

    public void Add(MoneyUnitChange change) => db.Set<MoneyUnitChange>().Add(change);

    public async Task RelabelAsync(int tenantId, bool toToman, CancellationToken ct)
    {
        foreach (var table in Tables.Where(x => !x.AlwaysOwnUnit && (x.Flag ?? x.Unit) is not null))
        {
            var (name, column) = Names(table);
            var sets = new List<string>();
            if (table.Flag is not null)
            {
                // A row in the other unit was shown converted; its number becomes the one people saw.
                sets.AddRange(table.Amounts.Select(x => $"{column(x)} = CASE WHEN {column(table.Flag)} = @old THEN {column(x)} ELSE {Converted(column(x), Property(table, x), !toToman)} END"));
                sets.Add($"{column(table.Flag)} = @new");
            }
            if (table.Unit is not null)
                sets.Add($"{column(table.Unit)} = @newUnit");
            await ExecuteAsync($"UPDATE {name} SET {string.Join(", ", sets)} WHERE TenantId = @tenant", tenantId, toToman, ct);
        }
        foreach (var rule in await RulesAsync(tenantId, ct))
        {
            if (rule.IsToman == toToman)
                Convert(rule, !toToman);
            rule.IsToman = toToman;
        }
    }

    public async Task<List<MoneyKind>> CountAsync(int tenantId, bool toToman, bool relabelled, CancellationToken ct)
    {
        var kinds = new List<MoneyKind>();
        foreach (var table in Tables)
        {
            var (name, column) = Names(table);
            var inexact = toToman
                ? string.Join(" OR ", table.Amounts.Select(x => $"{Converted(column(x), Property(table, x), true)} * 10 <> {column(x)}"))
                : "1 = 0";
            var row = (await QueryAsync($"""
                SELECT COUNT(*), ISNULL(SUM(CASE WHEN {inexact} THEN 1 ELSE 0 END), 0) FROM {name}
                WHERE TenantId = @tenant AND ({string.Join(" OR ", table.Amounts.Select(x => $"{column(x)} <> 0"))}){Scope(table, column, relabelled)}
                """, tenantId, toToman, ct))[0];
            var (count, rest) = ((int)row[0], (int)row[1]);
            if (table.Title is not null)
                kinds.Add(new MoneyKind(table.Title, count, rest));
            else
                kinds[^1] = kinds[^1] with { Inexact = kinds[^1].Inexact + rest };
        }

        var links = (await LinksAsync(tenantId, !toToman, ct)).Select(x => Price(x.Json)).Where(x => x != 0).ToList();
        kinds.Add(new MoneyKind(LinksTitle, links.Count, toToman ? links.Count(x => x % 10 != 0) : 0));

        var rules = (await RulesAsync(tenantId, ct)).Where(x => Applies(x, toToman, relabelled) && HasMoney(x)).ToList();
        kinds.Add(new MoneyKind(RatesTitle, rules.Count, toToman ? rules.Count(x => !IsPercent(x) && decimal.Round(x.Rate / 10, 3) * 10 != x.Rate) : 0));

        var deposit = Amount((await DepositAsync(tenantId, ct))?.Value);
        kinds.Add(new MoneyKind(DepositTitle, deposit == 0 ? 0 : 1, toToman && deposit % 10 != 0 ? 1 : 0));
        return kinds;
    }

    public async Task ConvertAsync(int tenantId, bool toToman, bool relabelled, CancellationToken ct)
    {
        foreach (var table in Tables)
        {
            var (name, column) = Names(table);
            var sets = table.Amounts.Select(x => $"{column(x)} = {Converted(column(x), Property(table, x), toToman)}").ToList();
            if (table.Flag is not null)
                sets.Add($"{column(table.Flag)} = @new");
            if (table.Unit is not null)
                sets.Add($"{column(table.Unit)} = @newUnit");
            await ExecuteAsync($"UPDATE {name} SET {string.Join(", ", sets)} WHERE TenantId = @tenant{Scope(table, column, relabelled)}", tenantId, toToman, ct);
        }

        // The customer pays the same money as before: price and unit of a link move together.
        foreach (var (link, json) in await LinksAsync(tenantId, !toToman, ct))
        {
            json["Price"] = Times(Price(json), toToman);
            json["IsToman"] = toToman;
            link.JsonData = json.ToJsonString();
        }
        foreach (var rule in (await RulesAsync(tenantId, ct)).Where(x => Applies(x, toToman, relabelled)))
        {
            Convert(rule, toToman);
            rule.IsToman = toToman;
        }
        if (await DepositAsync(tenantId, ct) is { } deposit && Amount(deposit.Value) is var amount and not 0)
            deposit.Value = Times(amount, toToman).ToString("0.####", CultureInfo.InvariantCulture);
    }

    public async Task<Dictionary<string, string>> FingerprintAsync(int tenantId, CancellationToken ct)
    {
        var prints = new Dictionary<string, string>();
        async Task AddAsync(string title, string table, string where, params string[] columns)
        {
            var text = string.Join(", '|', ", columns);
            var row = (await QueryAsync($"SELECT COUNT(*), ISNULL(MAX(Id), 0), ISNULL(CHECKSUM_AGG(CHECKSUM(CONCAT(Id, '|', {text}))), 0) FROM {table} WHERE TenantId = @tenant{where}",
                tenantId, false, ct))[0];
            prints[title] = $"{prints.GetValueOrDefault(title)}{row[0]}.{row[1]}.{row[2]};";
        }

        string title = null;
        foreach (var table in Tables)
        {
            var (name, column) = Names(table);
            await AddAsync(title = table.Title ?? title, name, table.Where is null ? "" : $" AND {table.Where}", table.Amounts.Append(table.Flag).OfType<string>().Select(column).ToArray());
        }
        await AddAsync(LinksTitle, Name<ShortUrl>(), $" AND ShortUrlType = {(int)ShortUrlTypes.Payment}", "JsonData");
        await AddAsync(DepositTitle, Name<Setting>(), $" AND [Key] = '{SettingKeys.DefaultDepositAmount}'", "[Value]");
        // The rules are changed through the context, so a query would not see them yet.
        var rules = (await RulesAsync(tenantId, ct)).OrderBy(x => x.Id).ToList();
        var parts = rules.Select(x => FormattableString.Invariant($"{x.Id}|{x.Rate:0.###}|{x.IsToman}|{x.TiersJson}|{x.ClipAmountsJson}"));
        prints[RatesTitle] = System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(string.Join('\n', parts))))[..16];
        return prints;
    }

    public async Task ResetOpenScreensAsync(int tenantId, DateTime utcNow, CancellationToken ct)
    {
        await db.Set<UserSession>().IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.RevokedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedUtc, utcNow).SetProperty(x => x.RevokeReason, SessionRevokeReasons.MoneyUnitChanged), ct);
        await db.Set<LoginTicket>().IgnoreQueryFilters().Where(x => x.TenantId == tenantId).ExecuteDeleteAsync(ct);
        await db.Set<CustomerBalanceOperation>().IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Kind == CustomerBalanceOperationKinds.DebtSmsPreview && x.ExpiresAt > utcNow)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, utcNow), ct);
    }

    // ---- rows that are changed in code

    private Task<List<StaffPayRule>> RulesAsync(int tenantId, CancellationToken ct)
        => db.Set<StaffPayRule>().IgnoreQueryFilters().Where(x => x.TenantId == tenantId).ToListAsync(ct);

    private static bool Applies(StaffPayRule rule, bool toToman, bool relabelled) => relabelled || rule.IsToman != toToman;
    private static bool IsPercent(StaffPayRule rule) => rule.Method == StaffPayMethod.Percent;
    private static bool HasMoney(StaffPayRule rule) => (!IsPercent(rule) && rule.Rate != 0) || rule.TiersJson is not null || rule.ClipAmountsJson is not null;

    /// <summary>The same split as <c>StaffPayText.ToRule</c>: of a percentage only the limits of the tiers are money.</summary>
    private static void Convert(StaffPayRule rule, bool toToman)
    {
        var percent = IsPercent(rule);
        if (!percent)
            rule.Rate = Times(rule.Rate, toToman);
        rule.TiersJson = StaffPayText.Write(StaffPayText.Tiers(rule)
            .Select(x => percent ? new PayTier(Times(x.Above, toToman), x.Rate) : new PayTier(x.Above, Times(x.Rate, toToman))).ToList());
        rule.ClipAmountsJson = StaffPayText.Write(StaffPayText.Clips(rule).Select(x => x with { Amount = Times(x.Amount, toToman) }).ToList());
    }

    private async Task<List<(ShortUrl Link, JsonObject Json)>> LinksAsync(int tenantId, bool isToman, CancellationToken ct)
        => (await db.Set<ShortUrl>().IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.ShortUrlType == ShortUrlTypes.Payment && x.JsonData != null).ToListAsync(ct))
            .Select(x => (Link: x, Json: JsonNode.Parse(x.JsonData) as JsonObject))
            .Where(x => x.Json?["IsToman"] is JsonValue unit && unit.GetValueKind() is JsonValueKind.True or JsonValueKind.False && x.Json["IsToman"].GetValue<bool>() == isToman)
            .ToList();

    private static decimal Price(JsonObject json) => json["Price"]?.GetValue<decimal>() ?? 0;

    private Task<Setting> DepositAsync(int tenantId, CancellationToken ct)
        => db.Set<Setting>().IgnoreQueryFilters().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == SettingKeys.DefaultDepositAmount, ct);

    private static decimal Amount(string text) => decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : 0;
    private static decimal Times(decimal amount, bool toToman) => toToman ? amount / 10 : amount * 10;

    // ---- SQL

    private static string Scope(Table table, Func<string, string> column, bool relabelled)
        => (table.Where is null ? "" : $" AND {table.Where}")
           + (table.Flag is not null && (!relabelled || table.AlwaysOwnUnit) ? $" AND {column(table.Flag)} = @old" : "");

    /// <summary>To toman the result is rounded to the column; <see cref="CountAsync"/> refuses the conversion where that would lose something.</summary>
    private static string Converted(string column, IProperty property, bool toToman)
    {
        if (toToman)
            return property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?)
                ? $"CAST({column} / 10 AS {property.GetColumnType()})"
                : $"({column} / 10)";
        // An int column ends at 2,147,483,647; a limit above it is no limit anyway.
        return property.ClrType == typeof(int?) || property.ClrType == typeof(int)
            ? $"CASE WHEN {column} > 214748364 THEN 2147483647 ELSE {column} * 10 END"
            : $"{column} * 10";
    }

    private IProperty Property(Table table, string path) => Property(db.Model, table, path);

    /// <summary><c>Fee.Amount</c> is a column of the value object «Fee» in the row's own table.</summary>
    internal static IProperty Property(IModel model, Table table, string path)
    {
        var type = model.FindEntityType(table.Entity)!;
        var parts = path.Split('.');
        return (parts.Length == 2 ? type.FindComplexProperty(parts[0])?.ComplexType.FindProperty(parts[1]) : type.FindProperty(path))
               ?? throw new InvalidOperationException($"{table.Entity.Name}.{path} is not mapped.");
    }

    private (string Table, Func<string, string> Column) Names(Table table) => Names(db.Model, table);

    internal static (string Table, Func<string, string> Column) Names(IModel model, Table table)
    {
        var type = model.FindEntityType(table.Entity)!;
        var store = StoreObjectIdentifier.Table(type.GetTableName()!, type.GetSchema() ?? model.GetDefaultSchema());
        return ($"[{store.Schema}].[{store.Name}]", path => $"[{Property(model, table, path).GetColumnName(store)}]");
    }

    private string Name<T>()
    {
        var type = db.Model.FindEntityType(typeof(T))!;
        return $"[{type.GetSchema() ?? db.Model.GetDefaultSchema()}].[{type.GetTableName()}]";
    }

    private static object[] Parameters(int tenantId, bool toToman) =>
    [
        new SqlParameter("@tenant", tenantId), new SqlParameter("@new", toToman), new SqlParameter("@old", !toToman),
        new SqlParameter("@newUnit", toToman ? "IRT" : "IRR")
    ];

    private async Task ExecuteAsync(string sql, int tenantId, bool toToman, CancellationToken ct)
    {
        db.Database.SetCommandTimeout(Timeout);
        await db.Database.ExecuteSqlRawAsync(sql, Parameters(tenantId, toToman), ct);
    }

    private async Task<List<object[]>> QueryAsync(string sql, int tenantId, bool toToman, CancellationToken ct)
    {
        db.Database.SetCommandTimeout(Timeout);
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            command.CommandTimeout = (int)Timeout.TotalSeconds;
            command.Transaction = db.Database.CurrentTransaction is { } transaction
                ? Microsoft.EntityFrameworkCore.Storage.DbContextTransactionExtensions.GetDbTransaction(transaction) : null;
            command.Parameters.AddRange(Parameters(tenantId, toToman));
            await using var reader = await command.ExecuteReaderAsync(ct);
            var rows = new List<object[]>();
            while (await reader.ReadAsync(ct))
            {
                var row = new object[reader.FieldCount];
                reader.GetValues(row);
                rows.Add(row);
            }
            return rows;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
