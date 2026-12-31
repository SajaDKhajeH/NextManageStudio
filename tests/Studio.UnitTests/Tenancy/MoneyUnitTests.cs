using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Tenants.MoneyUnit;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Shared.Constants;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Tenancy;

internal sealed class NoAlertSignal : IAlertEvaluationSignal { public void MarkDirty(int tenantId) { } }

/// <summary>Remembers what was asked of it; the SQL itself is tested against a real server (<c>MoneyUnitIntegrationTests</c>).</summary>
internal sealed class FakeMoneyUnitStore : IMoneyUnitStore
{
    public List<MoneyUnitChange> Changes { get; } = [];
    public List<string> Calls { get; } = [];
    public List<MoneyKind> Kinds { get; set; } = [new("فاکتورها", 3, 0), new("چک‌ها", 0, 0)];
    public Dictionary<string, string> Print { get; set; } = new() { ["فاکتورها"] = "a", ["چک‌ها"] = "b" };

    public Task<MoneyUnitChange> LastChangeAsync(int tenantId, CancellationToken ct) => Task.FromResult(Changes.LastOrDefault()!);
    public void Add(MoneyUnitChange change) => Changes.Add(change);
    public Task RelabelAsync(int tenantId, bool toToman, CancellationToken ct) { Calls.Add("relabel"); return Task.CompletedTask; }
    public Task<List<MoneyKind>> CountAsync(int tenantId, bool toToman, bool relabelled, CancellationToken ct) => Task.FromResult(Kinds);
    public Task ConvertAsync(int tenantId, bool toToman, bool relabelled, CancellationToken ct) { Calls.Add($"convert to {(toToman ? "toman" : "rial")}, relabelled {relabelled}"); return Task.CompletedTask; }
    public Task<Dictionary<string, string>> FingerprintAsync(int tenantId, CancellationToken ct) => Task.FromResult(new Dictionary<string, string>(Print));
    public Task ResetOpenScreensAsync(int tenantId, DateTime utcNow, CancellationToken ct) { Calls.Add("reset"); return Task.CompletedTask; }
}

public class MoneyUnitTests
{
    private readonly IStudioUnitOfWork uow = ScheduleNotificationDoubles.Create().Uow;
    private readonly FakeMoneyUnitStore store = new();
    private readonly MoneyUnitChanges money;

    public MoneyUnitTests()
    {
        money = new MoneyUnitChanges(uow, store, new NoAlertSignal());
        uow.Tenants.Add(new Tenant { Id = 2 });
        uow.Settings.Add(new Setting { TenantId = 2, Key = SettingKeys.IsToman, Value = "1" });
    }

    private string Unit => uow.Settings.Single(x => x.TenantId == 2 && x.Key == SettingKeys.IsToman).Value;
    private Task<bool> Set(bool toToman) => uow.ExecuteInTransactionAsync(async ct => Result<bool>.Ok(await money.SetUnitAsync(2, toToman, "root", ct)), default)
        .ContinueWith(x => x.Result.Data);
    private Task<Result<MoneyConversionDto>> Convert(bool toToman)
        => new ConvertMoneyCommandHandler(uow, money, NullLogger<ConvertMoneyCommandHandler>.Instance).Handle(new(2, toToman, "root"), default);
    private async Task<MoneyConversionDto> Preview(bool toToman)
        => (await new GetMoneyConversionQueryHandler(uow, money).Handle(new(2, toToman), default)).Data;

    [Fact]
    public async Task Changing_the_unit_converts_nothing_and_signs_the_staff_out()
    {
        Assert.True(await Set(false));
        Assert.Equal("0", Unit);
        Assert.Equal(["relabel", "reset"], store.Calls);

        Assert.False(await Set(false)); // saved again without a change
        Assert.Equal(["relabel", "reset"], store.Calls);
        Assert.Single(store.Changes);
    }

    [Fact]
    public async Task After_a_change_the_amounts_are_converted_on_request_and_only_once()
    {
        await Set(false);
        var preview = await Preview(false);
        Assert.True(preview is { FromToman: true, ToToman: false, UnitChangesToo: false, Refusal: null });
        Assert.Equal([new MoneyKindDto("فاکتورها", 3)], preview.Items); // nothing recorded = not listed

        Assert.True((await Convert(false)).Success);
        Assert.Contains("convert to rial, relabelled True", store.Calls);
        Assert.Equal("root", store.Changes.Single().ConvertedBy);

        store.Calls.Clear();
        Assert.Equal(ErrorType.Conflict, (await Convert(false)).ErrorType);
        Assert.Empty(store.Calls);
    }

    [Fact]
    public async Task The_unit_and_the_amounts_can_change_together()
    {
        Assert.True((await Preview(false)).UnitChangesToo);
        Assert.Equal("1", Unit);

        Assert.True((await Convert(false)).Success);
        Assert.Equal("0", Unit);
        Assert.Equal(["convert to rial, relabelled False", "reset"], store.Calls);
        Assert.NotNull((await Preview(false)).Refusal);
    }

    [Fact]
    public async Task Something_recorded_in_the_new_unit_stops_the_conversion_and_is_named()
    {
        await Set(false);
        store.Print["چک‌ها"] = "c";

        var refused = await Convert(false);
        Assert.Equal(ErrorType.Conflict, refused.ErrorType);
        Assert.Contains("چک‌ها", refused.Message);
        Assert.DoesNotContain("فاکتورها", refused.Message);
        Assert.Null(store.Changes.Single().ConvertedAtUtc);
    }

    [Fact]
    public async Task Putting_the_unit_back_leaves_nothing_to_convert()
    {
        await Set(false);
        Assert.NotNull((await Preview(true)).Warning); // the amounts may be in toman already
        await Set(true);

        Assert.NotNull((await Preview(true)).Refusal);
        Assert.Null((await Preview(false)).Warning);
    }

    [Fact]
    public async Task An_amount_without_an_exact_value_in_the_other_unit_stops_the_conversion()
    {
        store.Kinds = [new("فاکتورها", 3, 0), new("هزینه‌ها", 9, 2)];
        await Set(false);
        var refused = await Convert(false);
        Assert.Equal(ErrorType.Conflict, refused.ErrorType);
        Assert.Contains("هزینه‌ها (2 مورد)", refused.Message);
    }

    [Fact]
    public async Task An_unknown_studio_is_not_found()
        => Assert.Equal(ErrorType.NotFound, (await new ConvertMoneyCommandHandler(uow, money, NullLogger<ConvertMoneyCommandHandler>.Instance)
            .Handle(new(99, false), default)).ErrorType);

    /// <summary>A new amount that nobody adds to the list would stay in the old unit after a conversion.</summary>
    [Fact]
    public void Every_decimal_column_is_either_converted_or_named_as_no_amount()
    {
        using var db = TestStudioDbContext.Create(null);
        var known = MoneyUnitStore.Tables.SelectMany(t => t.Amounts.Select(a => (t.Entity, a)))
            .Concat(MoneyUnitStore.NotConverted.Select(x => (x.Entity, x.Property))).ToHashSet();

        static bool IsDecimal(Microsoft.EntityFrameworkCore.Metadata.IProperty p) => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?);
        var missing = db.Model.GetEntityTypes().SelectMany(e => e.GetProperties().Where(IsDecimal).Select(p => (e.ClrType, p.Name))
                .Concat(e.GetComplexProperties().SelectMany(c => c.ComplexType.GetProperties().Where(IsDecimal).Select(p => (e.ClrType, $"{c.Name}.{p.Name}")))))
            .Where(x => !known.Contains(x)).Select(x => $"{x.Item1.Name}.{x.Item2}").ToList();

        Assert.Empty(missing);
        // Every name of the list exists in the model.
        Assert.All(MoneyUnitStore.Tables, t => Assert.All(t.Amounts.Append(t.Flag).Append(t.Unit).OfType<string>(), x => MoneyUnitStore.Property(db.Model, t, x)));
    }
}
