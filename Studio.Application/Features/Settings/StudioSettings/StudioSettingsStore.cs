using Studio.Application.Dtos;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Dtos.SettingJsons;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Studio.Application.Features.Settings.StudioSettings;

/// <summary>
/// The one place that maps the tenant's key/value <see cref="Setting"/> rows to the Settings.aspx model and back, and
/// the one place other features read those values from (invoice tax, booking deposit rule, modal defaults), so the
/// page and its consumers can never disagree. Missing rows keep the legacy behaviour.
/// </summary>
public static class StudioSettingsStore
{
    /// <summary>Pseudo key (never stored in <c>Setting</c>) that carries the survey module switch.</summary>
    public const string SurveyEnabledKey = "survey.enabled";

    public const string PaymentTabOnline = "online";
    public const string PaymentTabInPerson = "inPerson";

    public static readonly string[] SectionNames =
    [
        SettingKeys.JsonKeys.FastRegister.Child,
        SettingKeys.JsonKeys.FastRegister.Mother,
        SettingKeys.JsonKeys.FastRegister.Father
    ];

    /// <summary>Same values as the <c>turn_Duration</c> select in MasPage.Master; 0 = "choose manually".</summary>
    public static readonly int[] AllowedDurations = [0, 15, 30, 45, 60, 75, 90, 105, 120, 135, 150, 165, 180];

    /// <summary>Project-time sections that can be hidden — the keys Settings.aspx and project-registration.js use.</summary>
    private static readonly (string Name, Func<VisibleTimeSectionsDto, bool> IsVisible)[] TimeSections =
    [
        ("team", x => x.Team),
        ("photo", x => x.Photo),
        ("video", x => x.Video),
        ("album", x => x.Album),
        ("equipment", x => x.Equipment)
    ];

    /// <summary>Suggested rate shown when tax was never configured.</summary>
    public const byte SuggestedTaxPercent = 10;

    private sealed record ProfileKeys(string Tab, string PayType, string CashBank);

    private static readonly ProfileKeys DepositKeys = new(
        SettingKeys.DepositDefaultPaymentTab, SettingKeys.DepositDefaultPayTypeId, SettingKeys.DepositDefaultCashBankId);
    private static readonly ProfileKeys DebtKeys = new(
        SettingKeys.DebtDefaultPaymentTab, SettingKeys.DebtDefaultPayTypeId, SettingKeys.DebtDefaultCashBankId);

    private static readonly string[] ManagedKeys =
    [
        SettingKeys.DefaultDepositAmount,
        SettingKeys.TaxPercent,
        SettingKeys.InvoiceTaxEnabled,
        SettingKeys.DefaultPaymentTab,
        SettingKeys.DefaultScheduleDurationMinutes,
        SettingKeys.RequireDepositToBook,
        SettingKeys.CustomerFastRegisterPriority,
        SettingKeys.LoyaltyClubEnabled,
        SettingKeys.DepositDefaultPaymentTab,
        SettingKeys.DepositDefaultPayTypeId,
        SettingKeys.DepositDefaultCashBankId,
        SettingKeys.DebtDefaultPaymentTab,
        SettingKeys.DebtDefaultPayTypeId,
        SettingKeys.DebtDefaultCashBankId,
        SettingKeys.DepositReminderEnabled,
        SettingKeys.DepositReminderHoursBefore,
        SettingKeys.DepositCancelHoursBefore,
        SettingKeys.DefaultBookingMethodId,
        SettingKeys.ShowMinimumPhotoCount,
        SettingKeys.ProjectTeamRoleOrder,
        SettingKeys.ProjectHiddenTimeSections,
        SettingKeys.LockScheduleLinkedTimeFields,
        SettingKeys.ExecutionTeamEnabled,
        SettingKeys.ExecutionTeamOrder
    ];

    private static readonly JsonSerializerOptions ReadJson = new() { PropertyNameCaseInsensitive = true };
    // The browser (MasPage AppConfig) reads this JSON raw, with camelCase names.
    private static readonly JsonSerializerOptions WriteJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static async Task<Dictionary<string, string>> LoadRawAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
    {
        var rows = await uow.Settings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && ManagedKeys.Contains(x.Key))
            .Select(x => new { x.Id, x.Key, x.Value })
            .ToListAsync(ct);

        // Duplicate keys (no unique index guaranteed): the first row wins, as in GetSettingQuery.
        var raw = rows
            .OrderBy(x => x.Id)
            .GroupBy(x => x.Key)
            .ToDictionary(g => g.Key, g => g.First().Value);

        // The survey switch is not a Setting row: it is the survey module's own persisted flag (one source of truth),
        // surfaced here as a pseudo key so the page model and its version fingerprint both cover it.
        raw[SurveyEnabledKey] = await Surveys.Common.SurveyEnabledStore.IsEnabledAsync(uow, ct) ? "1" : "0";
        return raw;
    }

    public static Task<List<ItemComboBoxDto>> BookingMethodsAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => uow.Items
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Active && x.CategoryId == (short)Categories.BookingMethod)
            .OrderBy(x => x.Priority)
            .ThenBy(x => x.Id)
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title })
            .ToListAsync(ct);

    /// <summary>Opaque fingerprint of the stored values; changes whenever any managed row changes.</summary>
    public static string Version(IReadOnlyDictionary<string, string> raw)
    {
        var canonical = string.Join("\n", ManagedKeys.Append(SurveyEnabledKey).Select(k => k + "=" + (raw.TryGetValue(k, out var v) ? v : "\0")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))[..16];
    }

    public static StudioSettingsDto Map(IReadOnlyDictionary<string, string> raw)
    {
        var taxPercent = ParseByte(Get(raw, SettingKeys.TaxPercent));
        var taxEnabled = IsTaxEnabled(raw, taxPercent);

        return new StudioSettingsDto
        {
            Financial = new FinancialSettingsDto
            {
                DepositWhenNoDebtAmount = DepositAmount(raw),
                InvoiceTaxEnabled = taxEnabled,
                InvoiceTaxRatePercent = taxPercent is > 0 ? taxPercent.Value : (taxEnabled ? 0 : SuggestedTaxPercent),
                DefaultPaymentTab = PaymentTab(raw),
                DepositPaymentDefaults = Profile(raw, DepositKeys),
                DebtPaymentDefaults = Profile(raw, DebtKeys),
                DepositReminderDefaults = DepositReminder(raw)
            },
            Appointment = new AppointmentSettingsDto
            {
                DefaultDurationMinutes = Duration(raw),
                RequireDepositToBook = Get(raw, SettingKeys.RequireDepositToBook) == "1",
                ShowMinimumPhotoCount = Get(raw, SettingKeys.ShowMinimumPhotoCount) == "1",
                DefaultBookingMethodId = ItemId(raw, SettingKeys.DefaultBookingMethodId)
            },
            ProjectRegistration = new ProjectRegistrationSettingsDto
            {
                TeamRoleOrder = TeamRoleOrder(raw),
                VisibleTimeSections = VisibleTimeSections(raw),
                LockScheduleLinkedTimeFields = LockEnabled(raw),
                ExecutionTeamEnabled = Get(raw, SettingKeys.ExecutionTeamEnabled) == "1",
                ExecutionTeamOrder = Execution.ExecutionOrder.Read(Get(raw, SettingKeys.ExecutionTeamOrder))
            },
            CustomerRegistration = new CustomerRegistrationSettingsDto
            {
                SectionOrder = SectionOrder(Get(raw, SettingKeys.CustomerFastRegisterPriority))
            },
            LoyaltyClubEnabled = Get(raw, SettingKeys.LoyaltyClubEnabled) == "1",
            SurveyEnabled = Get(raw, SurveyEnabledKey) == "1"
        };
    }

    public static FormDefaultsDto FormDefaults(IReadOnlyDictionary<string, string> raw) => new()
    {
        DepositWhenNoDebtAmount = DepositAmount(raw),
        DefaultPaymentTab = PaymentTab(raw),
        DepositPaymentDefaults = Profile(raw, DepositKeys),
        DebtPaymentDefaults = Profile(raw, DebtKeys),
        DefaultDurationMinutes = Duration(raw),
        RequireDepositToBook = Get(raw, SettingKeys.RequireDepositToBook) == "1",
        DefaultBookingMethodId = ItemId(raw, SettingKeys.DefaultBookingMethodId),
        ShowMinimumPhotoCount = Get(raw, SettingKeys.ShowMinimumPhotoCount) == "1",
        TeamRoleOrder = TeamRoleOrder(raw),
        VisibleTimeSections = VisibleTimeSections(raw),
        LockScheduleLinkedTimeFields = LockEnabled(raw)
    };

    private static bool LockEnabled(IReadOnlyDictionary<string, string> raw)
        => Get(raw, SettingKeys.LockScheduleLinkedTimeFields) == "1";

    /// <summary>Current tenant's lock preference, read inside the caller's transaction by project write paths.</summary>
    public static async Task<bool> LockScheduleLinkedTimeFieldsAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => await uow.Settings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.LockScheduleLinkedTimeFields)
            .OrderBy(x => x.Id)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) == "1";

    /// <summary>
    /// Writes <paramref name="settings"/> into tracked rows (the caller saves). An unset deposit removes its row, so
    /// <c>/Setting/DefaultDepositAmount</c> keeps answering 0 for "not set".
    /// </summary>
    public static async Task ApplyAsync(IStudioUnitOfWork uow, int tenantId, StudioSettingsDto settings, CancellationToken ct)
    {
        var rows = await uow.Settings
            .Where(x => x.TenantId == tenantId && ManagedKeys.Contains(x.Key))
            .OrderBy(x => x.Id)
            .ToListAsync(ct);

        void Set(string key, string value)
        {
            var matches = rows.Where(x => x.Key == key).ToList();
            if (value == null)
            {
                matches.ForEach(x => uow.Settings.Remove(x));
                return;
            }
            if (matches.Count == 0)
            {
                uow.Settings.Add(new Setting { TenantId = tenantId, Key = key, Value = value });
                return;
            }
            matches.ForEach(x => x.Value = value); // keep duplicates consistent
        }

        void SetProfile(ProfileKeys keys, PaymentDefaultsDto profile)
        {
            // null = an older client that does not know the profiles: leave the stored values alone.
            if (profile == null)
                return;
            Set(keys.Tab, profile.DefaultPaymentTab);
            Set(keys.PayType, profile.PayTypeId?.ToString(CultureInfo.InvariantCulture));
            Set(keys.CashBank, profile.CashBankId?.ToString(CultureInfo.InvariantCulture));
        }

        var f = settings.Financial;
        var a = settings.Appointment;
        SetProfile(DepositKeys, f.DepositPaymentDefaults);
        SetProfile(DebtKeys, f.DebtPaymentDefaults);
        if (f.DepositReminderDefaults is { } reminder)
        {
            Set(SettingKeys.DepositReminderEnabled, reminder.ReminderEnabled ? "1" : "0");
            Set(SettingKeys.DepositReminderHoursBefore, reminder.ReminderHoursBefore.ToString(CultureInfo.InvariantCulture));
            Set(SettingKeys.DepositCancelHoursBefore, reminder.CancelHoursBefore.ToString(CultureInfo.InvariantCulture));
        }
        Set(SettingKeys.DefaultDepositAmount, f.DepositWhenNoDebtAmount?.ToString(CultureInfo.InvariantCulture));
        Set(SettingKeys.InvoiceTaxEnabled, f.InvoiceTaxEnabled ? "1" : "0");
        Set(SettingKeys.TaxPercent, ((byte)f.InvoiceTaxRatePercent).ToString(CultureInfo.InvariantCulture));
        Set(SettingKeys.DefaultPaymentTab, f.DefaultPaymentTab);
        Set(SettingKeys.DefaultScheduleDurationMinutes, a.DefaultDurationMinutes.ToString(CultureInfo.InvariantCulture));
        Set(SettingKeys.RequireDepositToBook, a.RequireDepositToBook ? "1" : "0");
        // null = an older client that does not know the switch: leave the stored value alone.
        if (settings.SurveyEnabled.HasValue)
            await Surveys.Common.SurveyEnabledStore.SetEnabledAsync(uow, settings.SurveyEnabled.Value, ct);
        if (settings.LoyaltyClubEnabled.HasValue)
            Set(SettingKeys.LoyaltyClubEnabled, settings.LoyaltyClubEnabled.Value ? "1" : "0");

        if (a.DefaultBookingMethodSpecified)
            Set(SettingKeys.DefaultBookingMethodId, a.DefaultBookingMethodId?.ToString(CultureInfo.InvariantCulture));
        if (a.ShowMinimumPhotoCount.HasValue)
            Set(SettingKeys.ShowMinimumPhotoCount, a.ShowMinimumPhotoCount.Value ? "1" : "0");
        if (settings.ProjectRegistration?.TeamRoleOrder is { } roleOrder)
            Set(SettingKeys.ProjectTeamRoleOrder, roleOrder.Count == 0 ? null : string.Join(",", roleOrder));
        if (settings.ProjectRegistration?.VisibleTimeSections is { } visible)
        {
            var hidden = TimeSections.Where(x => !x.IsVisible(visible)).Select(x => x.Name).ToList();
            Set(SettingKeys.ProjectHiddenTimeSections, hidden.Count == 0 ? null : string.Join(",", hidden));
        }

        if (settings.ProjectRegistration?.LockScheduleLinkedTimeFields is { } lockFields)
            Set(SettingKeys.LockScheduleLinkedTimeFields, lockFields ? "1" : "0");

        if (settings.ProjectRegistration?.ExecutionTeamEnabled is { } executionEnabled)
            Set(SettingKeys.ExecutionTeamEnabled, executionEnabled ? "1" : "0");
        if (settings.ProjectRegistration?.ExecutionTeamOrder is { } executionOrder)
            Set(SettingKeys.ExecutionTeamOrder, Execution.ExecutionOrder.Write(executionOrder));

        var existingJson = rows.FirstOrDefault(x => x.Key == SettingKeys.CustomerFastRegisterPriority)?.Value;
        Set(SettingKeys.CustomerFastRegisterPriority, SectionOrderJson(existingJson, settings.CustomerRegistration.SectionOrder));
    }

    /// <summary>
    /// False when <paramref name="settings"/> picks a pay type, cash/bank or booking method that is not an active item of
    /// that category.
    /// An id equal to the stored one is not re-checked: the page sends back a since-deactivated default unchanged, and
    /// that must not block saving other settings (the modal simply leaves such a field empty).
    /// </summary>
    public static async Task<bool> NewItemsAreValidAsync(IStudioUnitOfWork uow, int tenantId,
        IReadOnlyDictionary<string, string> raw, StudioSettingsDto settings, CancellationToken ct)
    {
        var f = settings.Financial;
        var picks = new[]
            {
                (Profile: f.DepositPaymentDefaults, Keys: DepositKeys),
                (Profile: f.DebtPaymentDefaults, Keys: DebtKeys)
            }
            .Where(x => x.Profile != null)
            .SelectMany(x => new[]
            {
                (Id: x.Profile.PayTypeId, Stored: ItemId(raw, x.Keys.PayType), Category: (short)Categories.PayType),
                (Id: x.Profile.CashBankId, Stored: ItemId(raw, x.Keys.CashBank), Category: (short)Categories.FundAndBank)
            })
            .Append((Id: settings.Appointment?.DefaultBookingMethodId,
                Stored: ItemId(raw, SettingKeys.DefaultBookingMethodId), Category: (short)Categories.BookingMethod))
            .Where(x => x.Id.HasValue && x.Id != x.Stored)
            .ToList();
        if (picks.Count == 0)
            return true;

        var ids = picks.Select(x => x.Id.Value).Distinct().ToList();
        var items = await uow.Items
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Active && ids.Contains(x.Id))
            .Select(x => new { x.Id, x.CategoryId })
            .ToListAsync(ct);

        return picks.All(p => items.Any(i => i.Id == p.Id && i.CategoryId == p.Category));
    }

    /// <summary>Tax percent invoices must apply: 0 when tax is switched off on the settings page.</summary>
    public static async Task<byte> EffectiveTaxPercentAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
    {
        var raw = await LoadRawAsync(uow, tenantId, ct);
        var percent = ParseByte(Get(raw, SettingKeys.TaxPercent)) ?? 0;
        return IsTaxEnabled(raw, percent) ? percent : (byte)0;
    }

    public static async Task<bool> RequireDepositToBookAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => await uow.Settings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.RequireDepositToBook)
            .OrderBy(x => x.Id)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) == "1";

    /// <summary>The current tenant's deposit-link reminder defaults.</summary>
    public static async Task<DepositReminderDefaultsDto> DepositReminderDefaultsAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => DepositReminder(await LoadRawAsync(uow, tenantId, ct));

    /// <summary>Unset = switched off, 24 h / 12 h. Stored hours that make no sense fall back to those.</summary>
    private static DepositReminderDefaultsDto DepositReminder(IReadOnlyDictionary<string, string> raw)
    {
        static int? Hours(string value)
            => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var h)
               && h is > 0 and <= DepositReminderDefaultsDto.MaxHours ? h : null;

        var remind = Hours(Get(raw, SettingKeys.DepositReminderHoursBefore)) ?? Schedules.Notifications.ScheduleMessageCatalog.DefaultReminderHours;
        var cancel = Hours(Get(raw, SettingKeys.DepositCancelHoursBefore)) ?? DepositReminderDefaultsDto.DefaultCancelHours;
        if (cancel >= remind)
            (remind, cancel) = (Schedules.Notifications.ScheduleMessageCatalog.DefaultReminderHours, DepositReminderDefaultsDto.DefaultCancelHours);

        return new DepositReminderDefaultsDto
        {
            ReminderEnabled = Get(raw, SettingKeys.DepositReminderEnabled) == "1",
            ReminderHoursBefore = remind,
            CancelHoursBefore = cancel
        };
    }

    private static string Get(IReadOnlyDictionary<string, string> raw, string key)
        => raw.TryGetValue(key, out var value) ? value?.Trim() : null;

    private static byte? ParseByte(string value)
        => byte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var b) && b <= 100 ? b : null;

    private static bool IsTaxEnabled(IReadOnlyDictionary<string, string> raw, byte? percent)
        => Get(raw, SettingKeys.InvoiceTaxEnabled) switch
        {
            "1" => true,
            "0" => false,
            _ => percent is > 0 // legacy: a positive TaxPercent meant "on"
        };

    private static long? DepositAmount(IReadOnlyDictionary<string, string> raw)
        => decimal.TryParse(Get(raw, SettingKeys.DefaultDepositAmount), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d >= 0
            ? (long)decimal.Truncate(d)
            : null;

    private static string PaymentTab(IReadOnlyDictionary<string, string> raw)
        // Legacy modal opened on "in person".
        => Get(raw, SettingKeys.DefaultPaymentTab) == PaymentTabOnline ? PaymentTabOnline : PaymentTabInPerson;

    private static PaymentDefaultsDto Profile(IReadOnlyDictionary<string, string> raw, ProfileKeys keys) => new()
    {
        DefaultPaymentTab = Get(raw, keys.Tab) is PaymentTabOnline or PaymentTabInPerson ? Get(raw, keys.Tab) : PaymentTab(raw),
        PayTypeId = ItemId(raw, keys.PayType),
        CashBankId = ItemId(raw, keys.CashBank)
    };

    private static long? ItemId(IReadOnlyDictionary<string, string> raw, string key)
        => long.TryParse(Get(raw, key), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;

    private static string[] Split(IReadOnlyDictionary<string, string> raw, string key)
        => Get(raw, key)?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

    private static List<long> TeamRoleOrder(IReadOnlyDictionary<string, string> raw)
        => Split(raw, SettingKeys.ProjectTeamRoleOrder)
            .Select(x => long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

    private static VisibleTimeSectionsDto VisibleTimeSections(IReadOnlyDictionary<string, string> raw)
    {
        var hidden = Split(raw, SettingKeys.ProjectHiddenTimeSections);
        return new VisibleTimeSectionsDto
        {
            Team = !hidden.Contains("team"),
            Photo = !hidden.Contains("photo"),
            Video = !hidden.Contains("video"),
            Album = !hidden.Contains("album"),
            Equipment = !hidden.Contains("equipment")
        };
    }

    private static int Duration(IReadOnlyDictionary<string, string> raw)
        => int.TryParse(Get(raw, SettingKeys.DefaultScheduleDurationMinutes), out var m) && AllowedDurations.Contains(m) ? m : 0;

    private static FastRegisterJsonModel[] ParseSections(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return JsonSerializer.Deserialize<FastRegisterJsonModel[]>(json, ReadJson) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static List<string> SectionOrder(string json)
    {
        var known = ParseSections(json)
            .Where(x => x.Name != null && SectionNames.Contains(x.Name.ToLowerInvariant()))
            .OrderBy(x => x.Priority)
            .Select(x => x.Name.ToLowerInvariant())
            .Distinct()
            .ToList();
        // Sections missing from the stored JSON go last, in the default order.
        known.AddRange(SectionNames.Where(n => !known.Contains(n)));
        return known;
    }

    /// <summary>New priorities from <paramref name="order"/>; the first section opens expanded. Visibility is preserved.</summary>
    private static string SectionOrderJson(string existingJson, IReadOnlyList<string> order)
    {
        var existing = ParseSections(existingJson)
            .Where(x => x.Name != null)
            .GroupBy(x => x.Name.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());

        var models = order.Select((name, index) => new FastRegisterJsonModel
        {
            Name = name,
            Priority = index + 1,
            IsVisible = !existing.TryGetValue(name, out var old) || old.IsVisible,
            IsCollapsed = index > 0
        }).ToArray();

        return JsonSerializer.Serialize(models, WriteJson);
    }
}
