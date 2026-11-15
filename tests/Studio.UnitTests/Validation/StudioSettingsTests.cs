using Studio.Application.Features.Settings.StudioSettings;
using Studio.Shared.Constants;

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
