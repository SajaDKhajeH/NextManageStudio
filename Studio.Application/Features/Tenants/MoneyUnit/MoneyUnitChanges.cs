using System.Text.Json;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerBalances;
using Studio.Domain.Entities;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Tenants.MoneyUnit;

public sealed record MoneyKindDto(string Title, int Count);

/// <summary>What the key «تبدیل مبلغ‌ها» would do with the chosen unit.</summary>
/// <param name="FromToman">The unit the amounts were recorded in.</param>
/// <param name="UnitChangesToo">The studio still counts in the old unit, so the unit and the amounts change together.</param>
/// <param name="Refusal">Why it cannot run now; null = it can.</param>
/// <param name="Warning">Something to be sure of before running it.</param>
public sealed record MoneyConversionDto(bool FromToman, bool ToToman, bool UnitChangesToo, string Refusal, string Warning, List<MoneyKindDto> Items);

/// <summary>
/// The two separate things a platform admin can do with the money unit of a studio: change the unit (no amount changes), and
/// convert the recorded amounts (once per change). Callers own the transaction.
/// </summary>
public class MoneyUnitChanges(IStudioUnitOfWork uow, IMoneyUnitStore store, IAlertEvaluationSignal alerts)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string LockName(int tenantId) => $"studio-settings:{tenantId}";
    public static string Name(bool isToman) => isToman ? "تومان" : "ریال";

    /// <summary>Changes the unit only. False when the studio already counts in it.</summary>
    public async Task<bool> SetUnitAsync(int tenantId, bool toToman, string admin, CancellationToken ct)
    {
        await uow.AcquireExclusiveLockAsync(LockName(tenantId), ct);
        uow.UseTenant(tenantId);
        if (!await SaveUnitAsync(tenantId, toToman, ct))
            return false;

        var now = DateTime.UtcNow;
        var last = await store.LastChangeAsync(tenantId, ct);
        var change = NewChange(tenantId, toToman, admin, now);
        // Putting an unconverted change back: the amounts are again in the unit they were typed in, nothing is left to convert.
        if (IsOpen(last))
            last.UndoneAtUtc = change.UndoneAtUtc = now;

        await store.RelabelAsync(tenantId, toToman, ct);
        change.FingerprintJson = JsonSerializer.Serialize(await store.FingerprintAsync(tenantId, ct), Json);
        store.Add(change);
        await store.ResetOpenScreensAsync(tenantId, now, ct);
        return true;
    }

    public async Task<Result<MoneyConversionDto>> PreviewAsync(int tenantId, bool toToman, CancellationToken ct)
    {
        uow.UseTenant(tenantId);
        var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenantId, ct);
        var last = await store.LastChangeAsync(tenantId, ct);

        if (isToman != toToman)
        {
            var items = await store.CountAsync(tenantId, toToman, relabelled: false, ct);
            // The numbers may still be in the unit of before: only the admin knows which of the two the studio really means.
            var warning = IsOpen(last)
                ? $"آخرین بار واحد این آتلیه بدون تبدیل مبلغ‌ها به {Name(isToman)} تغییر کرده است. اگر عددها از همان موقع به {Name(toToman)} مانده‌اند، تبدیل لازم نیست: این پنجره را ببندید و فقط واحد را به {Name(toToman)} برگردانید."
                : null;
            return Found(!toToman, toToman, true, Inexact(items, toToman), warning, items);
        }

        if (!IsOpen(last))
            return Found(!toToman, toToman, false, $"مبلغ‌های این آتلیه به {Name(toToman)} است و چیزی برای تبدیل نمانده است.", null, []);

        var kinds = await store.CountAsync(tenantId, toToman, relabelled: true, ct);
        var before = JsonSerializer.Deserialize<Dictionary<string, string>>(last.FingerprintJson, Json);
        var changed = (await store.FingerprintAsync(tenantId, ct)).Where(x => before.GetValueOrDefault(x.Key) != x.Value).Select(x => x.Key).ToList();
        var refusal = changed.Count == 0
            ? Inexact(kinds, toToman)
            : $"بعد از تغییر واحد به {Name(toToman)}، در این بخش‌ها چیزی ثبت یا ویرایش شده است: {string.Join("، ", changed)}. " +
              "دیگر معلوم نیست کدام عدد به تومان است و کدام به ریال، برای همین تبدیل یک‌جا انجام نمی‌شود.";
        return Found(!toToman, toToman, false, refusal, null, kinds);
    }

    /// <summary>Converts what <see cref="PreviewAsync"/> shows, and changes the unit with it when that is still to be done.</summary>
    public async Task<Result<MoneyConversionDto>> ConvertAsync(int tenantId, bool toToman, string admin, CancellationToken ct)
    {
        await uow.AcquireExclusiveLockAsync(LockName(tenantId), ct);
        var preview = await PreviewAsync(tenantId, toToman, ct);
        var plan = preview.Data;
        if (plan.Refusal is not null)
            return Result<MoneyConversionDto>.Conflict(plan.Refusal);

        var now = DateTime.UtcNow;
        var change = await store.LastChangeAsync(tenantId, ct);
        if (plan.UnitChangesToo)
        {
            await SaveUnitAsync(tenantId, toToman, ct);
            store.Add(change = NewChange(tenantId, toToman, admin, now));
        }
        await store.ConvertAsync(tenantId, toToman, relabelled: !plan.UnitChangesToo, ct);

        change.ConvertedAtUtc = now;
        change.ConvertedBy = admin;
        change.ConvertedJson = JsonSerializer.Serialize(plan.Items, Json);
        await store.ResetOpenScreensAsync(tenantId, now, ct);
        return preview;
    }

    /// <summary>After the commit: the texts of the open alerts carry amounts too.</summary>
    public void RefreshAlerts(int tenantId) => alerts.MarkDirty(tenantId);

    private static bool IsOpen(MoneyUnitChange change) => change is { ConvertedAtUtc: null, UndoneAtUtc: null };

    private static MoneyUnitChange NewChange(int tenantId, bool toToman, string admin, DateTime now)
        => new() { TenantId = tenantId, ToToman = toToman, ChangedBy = admin, ChangedAtUtc = now };

    private static string Inexact(List<MoneyKind> kinds, bool toToman)
    {
        var rest = kinds.Where(x => x.Inexact > 0).ToList();
        return rest.Count == 0 ? null
            : $"این مبلغ‌ها به {Name(toToman)} عدد دقیقی نمی‌شوند و باید گرد شوند: {string.Join("، ", rest.Select(x => $"{x.Title} ({x.Inexact} مورد)"))}. " +
              "برای اینکه هیچ حسابی به هم نخورد، تبدیل انجام نمی‌شود.";
    }

    private static Result<MoneyConversionDto> Found(bool fromToman, bool toToman, bool unitChangesToo, string refusal, string warning, List<MoneyKind> kinds)
        => Result<MoneyConversionDto>.Ok(new MoneyConversionDto(fromToman, toToman, unitChangesToo, refusal, warning,
            kinds.Where(x => x.Count > 0).Select(x => new MoneyKindDto(x.Title, x.Count)).ToList()));

    private async Task<bool> SaveUnitAsync(int tenantId, bool toToman, CancellationToken ct)
    {
        var setting = await uow.Settings.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman, ct);
        if ((setting?.Value == "1") == toToman)
            return false; // a missing row already reads as rial everywhere
        if (setting is null)
            uow.Settings.Add(setting = new Setting { TenantId = tenantId, Key = SettingKeys.IsToman });
        setting.Value = toToman ? "1" : "0";
        return true;
    }
}
