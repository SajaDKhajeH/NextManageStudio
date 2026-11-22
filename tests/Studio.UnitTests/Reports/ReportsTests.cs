using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Constants.Authentication;
using Studio.Api.Controllers;
using Studio.Application.Features.Reports;
using Studio.Application.Features.Reports.Queries.GetAppointmentsReport;
using Studio.Application.Features.Reports.Queries.GetChequesReport;
using Studio.Application.Features.Reports.Queries.GetInvoicesReport;
using Studio.Application.Features.Reports.Queries.GetProductionReport;
using Studio.Application.Features.Reports.Queries.GetTrackingReport;
using Studio.Shared.Extentions;

namespace Studio.UnitTests.Reports;

/// <summary>Management reports: period maths, trend/breakdown folding, validation, filter literals, authorization.</summary>
public class ReportsTests
{
    // ---- period ---------------------------------------------------------------------------------------------------

    [Fact]
    public void Whole_year_covers_first_to_last_day_of_the_jalali_year()
    {
        var p = ReportPeriod.Create(1405, null); // 1405 is not a leap year → Esfand has 29 days

        Assert.Equal("1405/01/01", p.FromJalali);
        Assert.Equal("1405/12/29", p.ToJalali);
        Assert.False(p.Daily);
        Assert.Equal("1405/01/01".ToMiladi(), p.FromGregorian);
        Assert.Equal("1405/12/29".ToMiladi().AddDays(1), p.ToGregorianExclusive);
        Assert.Equal("1406/01/01".ToMiladi(), p.ToGregorianExclusive); // the exclusive end is exactly the next year's first day
    }

    [Theory]
    [InlineData(1405, 1, "1405/01/31", 31)]
    [InlineData(1405, 6, "1405/06/31", 31)]
    [InlineData(1405, 7, "1405/07/30", 30)]
    [InlineData(1403, 12, "1403/12/30", 30)] // leap year
    [InlineData(1404, 12, "1404/12/29", 29)]
    public void Single_month_ends_on_its_real_last_day(int year, int month, string last, int days)
    {
        var p = ReportPeriod.Create(year, month);

        Assert.True(p.Daily);
        Assert.Equal($"{year}/{month:00}/01", p.FromJalali);
        Assert.Equal(last, p.ToJalali);
        Assert.Equal(days, p.DaysInPeriodMonth);
        Assert.Equal(last.ToMiladi().AddDays(1), p.ToGregorianExclusive);
    }

    [Fact]
    public void Jalali_strings_compare_like_dates()
    {
        // The SQL filters rely on ordinal string comparison of fixed-width yyyy/MM/dd.
        var p = ReportPeriod.Create(1405, 3);
        Assert.True(string.CompareOrdinal("1405/03/15", p.FromJalali) >= 0 && string.CompareOrdinal("1405/03/15", p.ToJalali) <= 0);
        Assert.True(string.CompareOrdinal("1405/04/01", p.ToJalali) > 0);
        Assert.True(string.CompareOrdinal("1405/02/31", p.FromJalali) < 0);
    }

    // ---- trend / breakdown ----------------------------------------------------------------------------------------

    [Fact]
    public void Yearly_trend_has_twelve_points_and_ignores_bad_keys()
    {
        var trend = ReportPeriod.Create(1405, null).BuildTrend([("02", 10m), ("02", 5m), ("12", 1m), ("00", 99m), ("13", 99m), ("xx", 99m)], "unit");

        Assert.Equal(12, trend.Labels.Count);
        Assert.Equal("اردیبهشت", trend.Labels[1]);
        Assert.Equal(15, trend.Values[1]);
        Assert.Equal(1, trend.Values[11]);
        Assert.Equal(16, trend.Values.Sum());
        Assert.Equal("unit", trend.Label);
    }

    [Fact]
    public void Monthly_trend_is_a_day_series_of_that_months_length()
    {
        var trend = ReportPeriod.Create(1405, 7).BuildTrend([("30", 4m), ("01", 2m)], "x");

        Assert.Equal(30, trend.Values.Count);
        Assert.Equal(4, trend.Values[29]);
        Assert.Equal("1", trend.Labels[0]);
    }

    [Fact]
    public void Gregorian_days_are_folded_into_jalali_months_and_other_years_dropped()
    {
        var period = ReportPeriod.Create(1405, null);
        var inYear = "1405/02/10".ToMiladi();

        var trend = period.BuildTrendFromDays([(inYear, 3m), (inYear.AddDays(1), 2m), ("1404/12/29".ToMiladi(), 50m), ("1406/01/01".ToMiladi(), 50m)], "x");

        Assert.Equal(5, trend.Values[1]);
        Assert.Equal(5, trend.Values.Sum());

        var daily = ReportPeriod.Create(1405, 2).BuildTrendFromDays([(inYear, 3m)], "x");
        Assert.Equal(3, daily.Values[9]); // day 10
    }

    [Fact]
    public void Breakdown_keeps_top_categories_folds_the_rest_and_names_blanks()
    {
        var groups = new List<(string, decimal)> { ("a", 70), ("b", 60), ("c", 50), ("d", 40), ("e", 30), ("f", 20), ("g", 10), (null!, 5), ("zero", 0) };

        var breakdown = ReportPeriod.BuildBreakdown(groups);

        Assert.Equal(ReportRules.TopBreakdownItems, breakdown.Count);
        Assert.Equal(["a", "b", "c", "d", "e", ReportRules.OtherLabel], breakdown.Select(x => x.Label));
        Assert.Equal(20 + 10 + 5, breakdown.Last().Value);                // f + g + blank
        Assert.DoesNotContain(breakdown, x => x.Label == "zero");
        Assert.Equal(groups.Sum(g => g.Item2), breakdown.Sum(x => x.Value)); // nothing lost
    }

    [Fact]
    public void Paging_is_clamped_to_the_export_page()
    {
        Assert.Equal((0, ReportRules.MaxPageSize), ReportRules.NormalizePaging(-1, 100000));
        Assert.Equal((3, 1), ReportRules.NormalizePaging(3, 0));
    }

    // ---- production / cheque stage rules --------------------------------------------------------------------------

    [Fact]
    public void Stage_and_status_labels_round_trip()
    {
        foreach (var label in ReportRules.ProductionStages)
            Assert.Equal(label, GetProductionReportQueryHandler.StageLabel(GetProductionReportQueryHandler.StageCode(label)!.Value));
        foreach (var label in ReportRules.ProductionTypes)
            Assert.Equal(label, GetProductionReportQueryHandler.TypeLabel(GetProductionReportQueryHandler.TypeCode(label)!.Value));
        foreach (var label in ReportRules.ChequeStatuses)
            Assert.Equal(label, GetChequesReportQueryHandler.Label(GetChequesReportQueryHandler.Code(label)!.Value));
        Assert.Null(GetChequesReportQueryHandler.Code("نامعتبر"));
        Assert.Null(GetProductionReportQueryHandler.StageCode(""));
    }

    // ---- validation -----------------------------------------------------------------------------------------------

    [Fact]
    public void Shared_rules_reject_bad_year_month_and_paging()
    {
        var v = new GetInvoicesReportQueryValidator();

        Assert.True(v.Validate(new GetInvoicesReportQuery { Year = 1405 }).IsValid);
        Assert.True(v.Validate(new GetInvoicesReportQuery { Year = 1405, Month = 12, PageSize = ReportRules.MaxPageSize }).IsValid);
        Assert.False(v.Validate(new GetInvoicesReportQuery { Year = 0 }).IsValid);
        Assert.False(v.Validate(new GetInvoicesReportQuery { Year = 1405, Month = 13 }).IsValid);
        Assert.False(v.Validate(new GetInvoicesReportQuery { Year = 1405, Month = 0 }).IsValid);
        Assert.False(v.Validate(new GetInvoicesReportQuery { Year = 1405, PageSize = ReportRules.MaxPageSize + 1 }).IsValid);
        Assert.False(v.Validate(new GetInvoicesReportQuery { Year = 1405, PageIndex = -1 }).IsValid);
        Assert.False(v.Validate(new GetInvoicesReportQuery { Year = 1405, SearchText = new string('x', 101) }).IsValid);
    }

    [Fact]
    public void Text_filters_must_be_a_known_option()
    {
        Assert.True(new GetInvoicesReportQueryValidator().Validate(new GetInvoicesReportQuery { Year = 1405, PaymentStatus = ReportRules.Debtor }).IsValid);
        Assert.False(new GetInvoicesReportQueryValidator().Validate(new GetInvoicesReportQuery { Year = 1405, PaymentStatus = "x" }).IsValid);
        Assert.False(new GetAppointmentsReportQueryValidator().Validate(new GetAppointmentsReportQuery { Year = 1405, Status = "x" }).IsValid);
        Assert.False(new GetProductionReportQueryValidator().Validate(new GetProductionReportQuery { Year = 1405, Stage = "x" }).IsValid);
        Assert.False(new GetChequesReportQueryValidator().Validate(new GetChequesReportQuery { Year = 1405, Status = "x" }).IsValid);
        Assert.False(new GetTrackingReportQueryValidator().Validate(new GetTrackingReportQuery { Year = 1405, Result = "x" }).IsValid);
        Assert.True(new GetTrackingReportQueryValidator().Validate(new GetTrackingReportQuery { Year = 1405, Status = ReportRules.TrackClosed, Result = ReportRules.TrackSuccess }).IsValid);
    }

    // ---- frontend contract ----------------------------------------------------------------------------------------

    /// <summary>
    /// The page sends the option TEXTS it shows (Persian, with zero-width non-joiners); the backend compares them as
    /// literals. This reads the real page script and fails if any literal drifts. Skipped when the frontend folder is not
    /// next to the backend (e.g. a backend-only checkout).
    /// </summary>
    [Fact]
    public void Filter_literals_match_the_management_reports_page()
    {
        var script = FindFrontendFile("assets/js/studio-v3/studio-reports-v1.js");
        if (script is null) return;
        var text = File.ReadAllText(script);

        string[][] groups =
        [
            ReportRules.PaymentStatuses, ReportRules.AppointmentStatuses, ReportRules.ProductionTypes, ReportRules.ProductionStages,
            ReportRules.ChequeStatuses, ReportRules.TrackStatuses, ReportRules.TrackResults
        ];
        foreach (var literal in groups.SelectMany(g => g))
            Assert.True(text.Contains($"'{literal}'"), $"the page has no option '{literal}' — backend and frontend literals differ");
    }

    private static string? FindFrontendFile(string relative)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "frontend", relative);
            if (File.Exists(candidate)) return candidate;
            var sibling = Path.Combine(dir.FullName, "..", "frontend", relative);
            if (File.Exists(sibling)) return Path.GetFullPath(sibling);
        }
        return null;
    }

    /// <summary>The page reads these exact camelCase names (kpis[].key, trend.labels, rows[columnKey], total, lookups[filterKey]).</summary>
    [Fact]
    public void Payload_serializes_with_the_property_names_the_page_reads()
    {
        var payload = new ReportPayloadDto
        {
            Total = 7,
            Kpis = [ReportAggregates.Kpi("invoiceValue", 5)],
            Trend = new ReportTrendDto { Labels = ["a"], Values = [1], Label = "x" },
            Breakdown = [new ReportBreakdownDto { Label = "l", Value = 2 }],
            Rows = [new InvoiceReportRowDto { Code = "1", Customer = "c", InvoiceValue = 9, Balance = 3 }]
        };

        var json = System.Text.Json.JsonSerializer.Serialize(Studio.Application.Common.Result<ReportPayloadDto>.Ok(payload),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var data = doc.RootElement.GetProperty("data");

        Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(7, data.GetProperty("total").GetInt32());
        Assert.Equal("invoiceValue", data.GetProperty("kpis")[0].GetProperty("key").GetString());
        Assert.Equal(1, data.GetProperty("trend").GetProperty("labels").GetArrayLength());
        Assert.Equal("l", data.GetProperty("breakdown")[0].GetProperty("label").GetString());
        var row = data.GetProperty("rows")[0];
        Assert.Equal(9, row.GetProperty("invoiceValue").GetDecimal());
        Assert.Equal("c", row.GetProperty("customer").GetString());
    }

    // ---- authorization --------------------------------------------------------------------------------------------

    [Fact]
    public void Reports_are_staff_only_and_the_restricted_ones_admin_only()
    {
        var controller = typeof(ReportController);
        var classRoles = controller.GetCustomAttributes<AuthorizeAttribute>().Single().Roles;
        Assert.Equal(AuthRolesConstants.CoreStaffs, classRoles);

        var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttribute<HttpGetAttribute>() is not null).ToList();
        Assert.Equal(8, actions.Count); // 7 reports + lookups
        Assert.All(actions, a => Assert.Null(a.GetCustomAttribute<AllowAnonymousAttribute>()));

        var adminOnly = actions.Where(a => a.GetCustomAttribute<AuthorizeAttribute>()?.Policy == StudioPolicies.Admin).Select(a => a.Name).Order();
        Assert.Equal(["Cheques", "Expenses"], adminOnly);
        Assert.True(ReportRules.IsRestricted("expenses") && ReportRules.IsRestricted("cheques"));
        Assert.False(ReportRules.IsRestricted("invoices"));
    }

    [Fact]
    public void Reports_have_no_write_endpoints()
    {
        var writes = typeof(ReportController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes().Any(a => a is HttpPostAttribute or HttpPutAttribute or HttpPatchAttribute or HttpDeleteAttribute));
        Assert.Empty(writes);
    }
}
