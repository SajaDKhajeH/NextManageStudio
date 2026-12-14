using Studio.Application.Features.Settings.StudioSettings;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Validation;

/// <summary>Settings.aspx: legacy-compatible mapping of the key/value rows, version fingerprint and save validation.</summary>
public class StudioSettingsTests
{
    private static StudioSettingsDto Valid() => new()
    {
        Financial = new FinancialSettingsDto
        {
            DepositWhenNoDebtAmount = 500_000,
            InvoiceTaxEnabled = true,
            InvoiceTaxRatePercent = 9,
            DefaultPaymentTab = "online"
        },
        Appointment = new AppointmentSettingsDto { DefaultDurationMinutes = 30, RequireDepositToBook = true },
        CustomerRegistration = new CustomerRegistrationSettingsDto { SectionOrder = ["mother", "child", "father"] }
    };

    [Fact]
    public void Missing_rows_keep_the_legacy_behaviour()
    {
        var s = StudioSettingsStore.Map(new Dictionary<string, string>());

        Assert.Null(s.Financial.DepositWhenNoDebtAmount);
        Assert.False(s.Financial.InvoiceTaxEnabled);
        Assert.Equal(StudioSettingsStore.SuggestedTaxPercent, s.Financial.InvoiceTaxRatePercent);
        Assert.Equal("inPerson", s.Financial.DefaultPaymentTab);
        Assert.Equal(0, s.Appointment.DefaultDurationMinutes);
        Assert.False(s.Appointment.RequireDepositToBook);
        Assert.Equal(["child", "mother", "father"], s.CustomerRegistration.SectionOrder);
    }

    [Theory]
    [InlineData(null, null, null, false, 24, 12)]
    [InlineData("1", "48", "6", true, 48, 6)]
    [InlineData("1", "abc", "0", true, 24, 12)]
    [InlineData("0", "5", "10", false, 24, 12)] // cancel before the reminder makes no sense
    public void Deposit_reminder_defaults_are_read_from_the_stored_rows(
        string enabled, string remind, string cancel, bool expectedEnabled, int expectedRemind, int expectedCancel)
    {
        var raw = new Dictionary<string, string>();
        if (enabled != null) raw[SettingKeys.DepositReminderEnabled] = enabled;
        if (remind != null) raw[SettingKeys.DepositReminderHoursBefore] = remind;
        if (cancel != null) raw[SettingKeys.DepositCancelHoursBefore] = cancel;

        var d = StudioSettingsStore.Map(raw).Financial.DepositReminderDefaults;

        Assert.Equal((expectedEnabled, expectedRemind, expectedCancel), (d.ReminderEnabled, d.ReminderHoursBefore, d.CancelHoursBefore));
    }

    [Theory]
    [InlineData(24, 12, true)]
    [InlineData(12, 12, false)]
    [InlineData(6, 12, false)]
    [InlineData(24, 0, false)]
    [InlineData(721, 12, false)]
    public void The_reminder_must_come_before_the_cancellation(int remind, int cancel, bool valid)
    {
        var s = Valid();
        s.Financial.DepositReminderDefaults = new DepositReminderDefaultsDto { ReminderHoursBefore = remind, CancelHoursBefore = cancel };

        Assert.Equal(valid, new SaveStudioSettingsCommandValidator().Validate(new SaveStudioSettingsCommand(s, "v")).IsValid);
    }

    [Fact]
    public void Positive_legacy_tax_percent_means_tax_is_on_until_switched_off()
    {
        var legacy = StudioSettingsStore.Map(new Dictionary<string, string> { [SettingKeys.TaxPercent] = "9" });
        Assert.True(legacy.Financial.InvoiceTaxEnabled);
        Assert.Equal(9, legacy.Financial.InvoiceTaxRatePercent);

        var off = StudioSettingsStore.Map(new Dictionary<string, string>
        {
            [SettingKeys.TaxPercent] = "9",
            [SettingKeys.InvoiceTaxEnabled] = "0"
        });
        Assert.False(off.Financial.InvoiceTaxEnabled);
        Assert.Equal(9, off.Financial.InvoiceTaxRatePercent);
    }

    [Fact]
    public void Section_order_follows_stored_priorities_and_appends_missing_sections()
    {
        var s = StudioSettingsStore.Map(new Dictionary<string, string>
        {
            [SettingKeys.CustomerFastRegisterPriority] =
                """[{"name":"father","priority":1,"isVisible":true},{"name":"Child","priority":2,"isVisible":false}]"""
        });
        Assert.Equal(["father", "child", "mother"], s.CustomerRegistration.SectionOrder);
    }

    [Fact]
    public void Corrupt_json_and_unknown_values_fall_back_to_defaults()
    {
        var s = StudioSettingsStore.Map(new Dictionary<string, string>
        {
            [SettingKeys.CustomerFastRegisterPriority] = "{not json",
            [SettingKeys.DefaultScheduleDurationMinutes] = "17",
            [SettingKeys.DefaultPaymentTab] = "<script>",
            [SettingKeys.DefaultDepositAmount] = "abc"
        });
        Assert.Equal(["child", "mother", "father"], s.CustomerRegistration.SectionOrder);
        Assert.Equal(0, s.Appointment.DefaultDurationMinutes);
        Assert.Equal("inPerson", s.Financial.DefaultPaymentTab);
        Assert.Null(s.Financial.DepositWhenNoDebtAmount);
    }

    [Fact]
    public void Unset_payment_profiles_follow_the_shared_tab_and_preselect_nothing()
    {
        var raw = new Dictionary<string, string>
        {
            [SettingKeys.DefaultPaymentTab] = "online",
            [SettingKeys.DebtDefaultPayTypeId] = "abc",
            [SettingKeys.DebtDefaultCashBankId] = "-4"
        };
        var s = StudioSettingsStore.Map(raw);

        foreach (var profile in new[] { s.Financial.DepositPaymentDefaults, s.Financial.DebtPaymentDefaults })
        {
            Assert.Equal("online", profile.DefaultPaymentTab);
            Assert.Null(profile.PayTypeId);
            Assert.Null(profile.CashBankId);
        }
    }

    [Fact]
    public void Payment_profiles_are_independent_and_reach_the_modal_defaults()
    {
        var raw = new Dictionary<string, string>
        {
            [SettingKeys.DepositDefaultPaymentTab] = "online",
            [SettingKeys.DepositDefaultPayTypeId] = "11",
            [SettingKeys.DebtDefaultCashBankId] = "22"
        };
        var d = StudioSettingsStore.FormDefaults(raw);

        Assert.Equal("online", d.DepositPaymentDefaults.DefaultPaymentTab);
        Assert.Equal(11, d.DepositPaymentDefaults.PayTypeId);
        Assert.Null(d.DepositPaymentDefaults.CashBankId);
        Assert.Equal("inPerson", d.DebtPaymentDefaults.DefaultPaymentTab);
        Assert.Null(d.DebtPaymentDefaults.PayTypeId);
        Assert.Equal(22, d.DebtPaymentDefaults.CashBankId);
        Assert.NotEqual(StudioSettingsStore.Version(raw), StudioSettingsStore.Version(new Dictionary<string, string>()));
    }

    [Theory]
    [InlineData("cash", 1L)]
    [InlineData(null, 1L)]
    [InlineData("online", 0L)]
    [InlineData("online", -1L)]
    public void An_invalid_payment_profile_is_rejected(string tab, long payTypeId)
    {
        var s = Valid();
        s.Financial.DebtPaymentDefaults = new PaymentDefaultsDto { DefaultPaymentTab = tab, PayTypeId = payTypeId };

        Assert.False(new SaveStudioSettingsCommandValidator().Validate(new SaveStudioSettingsCommand(s, "v")).IsValid);
    }

    [Theory]
    [InlineData(5L, true)]   // active pay type
    [InlineData(6L, false)]  // inactive
    [InlineData(7L, false)]  // wrong category (cash/bank)
    [InlineData(8L, true)]   // inactive but already stored: must not block saving other settings
    public async Task Only_a_newly_picked_payment_item_must_be_active_and_of_its_category(long payTypeId, bool expected)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        foreach (var (id, category, active) in new[]
        {
            (5L, Categories.PayType, true), (6L, Categories.PayType, false),
            (7L, Categories.FundAndBank, true), (8L, Categories.PayType, false)
        })
            uow.Items.Add(new Item { Id = id, TenantId = 1, CategoryId = (short)category, Title = "x", Active = active });
        await uow.SaveChangesAsync(default);
        var raw = new Dictionary<string, string> { [SettingKeys.DebtDefaultPayTypeId] = "8" };
        var s = Valid();
        s.Financial.DebtPaymentDefaults = new PaymentDefaultsDto { DefaultPaymentTab = "online", PayTypeId = payTypeId };

        Assert.Equal(expected, await StudioSettingsStore.NewItemsAreValidAsync(uow, 1, raw, s, default));
    }

    [Fact]
    public void Display_preferences_default_to_hidden_photo_count_and_every_section_shown()
    {
        var s = StudioSettingsStore.Map(new Dictionary<string, string>());

        Assert.False(s.Appointment.ShowMinimumPhotoCount);
        Assert.Null(s.Appointment.DefaultBookingMethodId);
        Assert.Empty(s.ProjectRegistration.TeamRoleOrder);
        var v = s.ProjectRegistration.VisibleTimeSections;
        Assert.True(v.Team && v.Photo && v.Video && v.Album && v.Equipment);
    }

    [Fact]
    public async Task Display_preferences_are_saved_and_a_save_without_them_keeps_them()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        // exactly what the page posts: names in camelCase, ids possibly as strings
        var web = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var page = System.Text.Json.JsonSerializer.Deserialize<StudioSettingsDto>(
            """
            {"financial":{"invoiceTaxRatePercent":9,"defaultPaymentTab":"online"},
             "appointment":{"defaultDurationMinutes":0,"showMinimumPhotoCount":true,"defaultBookingMethodId":"5"},
             "customerRegistration":{"sectionOrder":["child","mother","father"]},
             "projectRegistration":{"teamRoleOrder":[4,2],"visibleTimeSections":{"team":true,"photo":false,"video":true,"album":false,"equipment":true}}}
            """, web);

        async Task<StudioSettingsDto> Save(StudioSettingsDto settings)
        {
            await StudioSettingsStore.ApplyAsync(uow, 1, settings, default);
            await uow.SaveChangesAsync(default);
            return StudioSettingsStore.Map(await StudioSettingsStore.LoadRawAsync(uow, 1, default));
        }

        var older = Valid(); // a client that knows none of the new fields
        foreach (var s in new[] { await Save(page), await Save(older) })
        {
            Assert.True(s.Appointment.ShowMinimumPhotoCount);
            Assert.Equal(5, s.Appointment.DefaultBookingMethodId);
            Assert.Equal([4L, 2L], s.ProjectRegistration.TeamRoleOrder);
            var v = s.ProjectRegistration.VisibleTimeSections;
            Assert.Equal((true, false, true, false, true), (v.Team, v.Photo, v.Video, v.Album, v.Equipment));
        }

        var cleared = Valid();
        cleared.Appointment.DefaultBookingMethodId = null; // explicitly "no default"
        cleared.ProjectRegistration = new ProjectRegistrationSettingsDto { TeamRoleOrder = [], VisibleTimeSections = new() };
        var after = await Save(cleared);
        Assert.Null(after.Appointment.DefaultBookingMethodId);
        Assert.Empty(after.ProjectRegistration.TeamRoleOrder);
        Assert.True(after.ProjectRegistration.VisibleTimeSections.Photo);
    }

    [Theory]
    [InlineData(5L, true)]
    [InlineData(6L, false)] // a pay type is not a booking method
    public async Task A_new_default_booking_method_must_be_one(long id, bool expected)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        uow.Items.Add(new Item { Id = 5, TenantId = 1, CategoryId = (short)Categories.BookingMethod, Title = "x", Active = true });
        uow.Items.Add(new Item { Id = 6, TenantId = 1, CategoryId = (short)Categories.PayType, Title = "x", Active = true });
        await uow.SaveChangesAsync(default);
        var s = Valid();
        s.Appointment.DefaultBookingMethodId = id;

        Assert.Equal(expected, await StudioSettingsStore.NewItemsAreValidAsync(uow, 1, new Dictionary<string, string>(), s, default));
    }

    [Fact]
    public void Version_changes_with_any_managed_value()
    {
        var a = new Dictionary<string, string> { [SettingKeys.TaxPercent] = "9" };
        var b = new Dictionary<string, string> { [SettingKeys.TaxPercent] = "10" };
        var unset = new Dictionary<string, string>();
        var empty = new Dictionary<string, string> { [SettingKeys.DefaultDepositAmount] = "" };

        Assert.Equal(StudioSettingsStore.Version(a), StudioSettingsStore.Version(new Dictionary<string, string>(a)));
        Assert.NotEqual(StudioSettingsStore.Version(a), StudioSettingsStore.Version(b));
        Assert.NotEqual(StudioSettingsStore.Version(unset), StudioSettingsStore.Version(empty));
    }

    [Fact]
    public void A_valid_save_passes_validation()
    {
        var result = new SaveStudioSettingsCommandValidator().Validate(new SaveStudioSettingsCommand(Valid(), "v"));
        Assert.True(result.IsValid, string.Join(", ", result.Errors));
    }

    [Theory]
    [InlineData("tax-fraction")]
    [InlineData("tax-range")]
    [InlineData("deposit-negative")]
    [InlineData("tab")]
    [InlineData("duration")]
    [InlineData("order-duplicate")]
    [InlineData("order-unknown")]
    [InlineData("version")]
    public void Invalid_values_are_rejected(string case_)
    {
        var s = Valid();
        var version = "v";
        switch (case_)
        {
        case "tax-fraction": s.Financial.InvoiceTaxRatePercent = 9.5m; break;
        case "tax-range": s.Financial.InvoiceTaxRatePercent = 101; break;
        case "deposit-negative": s.Financial.DepositWhenNoDebtAmount = -1; break;
        case "tab": s.Financial.DefaultPaymentTab = "cash"; break;
        case "duration": s.Appointment.DefaultDurationMinutes = 20; break;
        case "order-duplicate": s.CustomerRegistration.SectionOrder = ["child", "child", "father"]; break;
        case "order-unknown": s.CustomerRegistration.SectionOrder = ["child", "mother", "grandma"]; break;
        case "version": version = ""; break;
        }
        Assert.False(new SaveStudioSettingsCommandValidator().Validate(new SaveStudioSettingsCommand(s, version)).IsValid);
    }
}
