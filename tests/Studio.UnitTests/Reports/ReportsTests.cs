using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Controllers;
using Studio.Api.Filter;
using Studio.Application.Features.Reports;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Enums;
using System.Reflection;

namespace Studio.UnitTests.Reports;

/// <summary>Management reports: the period and its comparison, profit of a project, validation, access.</summary>
public class ReportsTests
{
    // ---- period ---------------------------------------------------------------------------------------------------

    [Theory]
    // a finished month against the whole one before it
    [InlineData("1405/09/01", "1405/09/30", ReportCompare.Previous, "1405/08/01", "1405/08/30")]
    [InlineData("1405/07/01", "1405/07/30", ReportCompare.Previous, "1405/06/01", "1405/06/31")]
    // the running month only against the same days
    [InlineData("1405/10/01", "1405/10/30", ReportCompare.Previous, "1405/09/01", "1405/09/09")]
    [InlineData("1405/10/01", "1405/10/30", ReportCompare.LastYear, "1404/10/01", "1404/10/09")]
    // a season, and a year over a leap year
    [InlineData("1405/07/01", "1405/09/30", ReportCompare.Previous, "1405/04/01", "1405/06/31")]
    [InlineData("1404/01/01", "1404/12/29", ReportCompare.Previous, "1403/01/01", "1403/12/30")]
    [InlineData("1405/01/01", "1405/12/29", ReportCompare.Previous, "1404/01/01", "1404/10/09")]
    // any other range: as many days right before it
    [InlineData("1405/08/05", "1405/08/14", ReportCompare.Previous, "1405/07/25", "1405/08/04")]
    [InlineData("1405/08/05", "1405/08/14", ReportCompare.LastYear, "1404/08/05", "1404/08/14")]
    public void A_period_is_compared_with_a_fair_one(string from, string to, ReportCompare compare, string expectedFrom, string expectedTo)
    {
        var against = new ReportPeriod(from, to).Comparison(compare, "1405/10/09");

        Assert.Equal((expectedFrom, expectedTo), (against.From, against.To));
    }

    [Fact]
    public void Without_a_comparison_there_is_no_second_period()
        => Assert.Null(new ReportPeriod("1405/09/01", "1405/09/30").Comparison(ReportCompare.None, "1405/10/09"));

    [Fact]
    public void The_part_ahead_is_cut_off()
    {
        Assert.Equal("1405/10/09", new ReportPeriod("1405/10/01", "1405/10/30").UpTo("1405/10/09").To);
        Assert.Equal("1405/09/30", new ReportPeriod("1405/09/01", "1405/09/30").UpTo("1405/10/09").To);
        Assert.Null(new ReportPeriod("1405/11/01", "1405/11/30").UpTo("1405/10/09"));
    }

    [Fact]
    public void Months_of_the_chart_cross_the_year()
        => Assert.Equal(["1404/11", "1404/12", "1405/01", "1405/02"], ReportPeriod.MonthsUntil("1405/02/31", 4));

    [Fact]
    public void Utc_bounds_follow_the_day_in_iran()
    {
        var period = new ReportPeriod("1405/10/09", "1405/10/09");
        Assert.Equal(1, period.Days);
        Assert.Equal(period.LocalFrom.AddMinutes(-210), period.UtcFrom);
        Assert.Equal(TimeSpan.FromDays(1), period.UtcToExclusive - period.UtcFrom);
    }

    // ---- profit ---------------------------------------------------------------------------------------------------

    private const byte Photographer = (byte)Domain.Enums.Roles.Photographer;
    private static readonly PayResult NoPay = new([], [], []);
    private static ProjectProfitCalculator Calculator(string? wagesFrom, PayResult pay) => new(wagesFrom, pay, x => "نفر " + x, _ => "عکاس");
    private static PayWork Work(StaffPayWork work = StaffPayWork.Time) => new() { ProjectId = 1, RoleId = Photographer, Work = work, Day = "1405/09/05" };

    [Fact]
    public void Profit_is_the_invoice_less_wages_equipment_and_linked_expenses()
    {
        var profit = Calculator(null, NoPay).Calculate(new ProfitFacts
        {
            Id = 1, Invoiced = 1000, HasAlbum = true,
            Team = [new("1405/09/05", Photographer, "عکاس", "سارا", 200, false), new("1405/09/05", Photographer, "عکاس", "رضا", 0, true)],
            Equipment = [new("کرین", 50)],
            Expenses = [new("چاپ آلبوم", "1405/09/20", "", 150)]
        });

        Assert.Equal((200, 50, 150), (profit.Sum(ProjectProfit.Wage), profit.Sum(ProjectProfit.Tool), profit.Sum(ProjectProfit.Expense)));
        Assert.Equal((400, 600), (profit.Costs, profit.Profit));
        Assert.Empty(profit.Missing); // «بدون دستمزد» is an answer, not a gap
    }

    [Fact]
    public void A_cost_nobody_entered_is_told_and_not_taken_for_zero()
    {
        var profit = Calculator(null, NoPay).Calculate(new ProfitFacts
        {
            Id = 1, Invoiced = 1000, HasAlbum = true,
            Team = [new("1405/09/05", Photographer, "عکاس", "سارا", 0, false)],
            Equipment = [new("کرین", 0)]
        });

        Assert.Equal(1000, profit.Profit);
        Assert.Equal(3, profit.Missing.Count);

        // A designer on the team is there for the ceremony: without a typed amount nothing is missing, with one it is a wage.
        ProfitTeamRow Sara(decimal fee) => new("1405/09/05", (byte)Domain.Enums.Roles.Designer, "طراح", "سارا", fee, false);
        var team = Calculator(null, NoPay).Calculate(new ProfitFacts { Id = 1, Invoiced = 1000, Team = [Sara(0), Sara(100)] });
        Assert.Equal((900m, 0), (team.Profit, team.Missing.Count));
    }

    [Fact]
    public void A_project_without_any_cost_is_unfinished_unless_no_pay_was_chosen()
    {
        var empty = new ProfitFacts { Id = 1, Invoiced = 1000 };
        Assert.Single(Calculator(null, NoPay).Calculate(empty).Missing);
        Assert.Empty(Calculator(null, NoPay).Calculate(empty with { Team = [new("1405/09/05", Photographer, "عکاس", "سارا", 0, true)] }).Missing);
    }

    [Fact]
    public void Staff_pay_replaces_the_typed_amounts_from_its_first_day()
    {
        var pay = new PayResult(
            [new PayLine { Work = Work(), UserId = 7, Kind = PayLineKind.Percent, Amount = 30 }, new PayLine { Work = Work(), UserId = 7, Kind = PayLineKind.Percent, Amount = 20 }],
            [new PayPending(Work(), 7, PayPendingReason.CustomerOwes, 50, null)], []);
        var profit = Calculator("1405/09/01", pay).Calculate(new ProfitFacts
        {
            Id = 1, Invoiced = 1000,
            // The first one is before staff pay began, so the typed amount is all there is.
            Team = [new("1405/08/20", Photographer, "عکاس", "سارا", 100, false), new("1405/09/05", Photographer, "عکاس", "سارا", 999, false)]
        });

        Assert.Equal([100, 50, 50], profit.Lines.Select(x => x.Amount));
        Assert.Equal([false, false, true], profit.Lines.Select(x => x.Expected));
        Assert.Equal(800, profit.Profit);
    }

    [Fact]
    public void Work_staff_pay_cannot_calculate_makes_the_project_incomplete()
    {
        var pay = new PayResult([], [], [new PayIssue(Work(StaffPayWork.Album), PayIssueCode.NoSheetCount), new PayIssue(Work(), PayIssueCode.OtherReserver)]);

        var missing = Calculator("1405/09/01", pay).Calculate(new ProfitFacts { Id = 1, Invoiced = 10 }).Missing;

        Assert.Contains("تعداد برگ", Assert.Single(missing));
    }

    // ---- validation -----------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("1405/09/01", "1405/09/30", true)]
    [InlineData("۱۴۰۵/۹/۱", "۱۴۰۵/۰۹/۳۰", true)]
    [InlineData("1405/09/30", "1405/09/01", false)]
    [InlineData("1405/09/01", "1405/09/31", false)] // no such day
    [InlineData("1400/01/01", "1405/01/01", false)] // too long
    [InlineData(null, "1405/09/01", false)]
    public void Only_a_real_period_is_accepted(string? from, string to, bool valid)
        => Assert.Equal(valid, new GetReportSummaryQueryValidator().Validate(new GetReportSummaryQuery { From = from, To = to }).IsValid);

    [Fact]
    public void A_list_is_read_in_pages()
    {
        var ask = new GetReportRowsQuery { From = "1405/09/01", To = "1405/09/30", List = ReportList.Sales };
        var validator = new GetReportRowsQueryValidator();
        Assert.True(validator.Validate(ask).IsValid);
        Assert.False(validator.Validate(ask with { PageSize = ReportRules.MaxPageSize + 1 }).IsValid);
        Assert.False(validator.Validate(ask with { Page = 0 }).IsValid);
        Assert.False(validator.Validate(ask with { List = 0 }).IsValid);
        Assert.False(validator.Validate(ask with { Search = new string('x', 101) }).IsValid);
    }

    // ---- access ---------------------------------------------------------------------------------------------------

    [Fact]
    public void One_page_access_opens_all_of_it_and_nothing_can_be_written()
    {
        var controller = typeof(ReportController);
        Assert.Equal(StudioPolicies.Staff, controller.GetCustomAttributes<AuthorizeAttribute>().Single().Policy);
        Assert.Equal(Pages.ManagementReports, controller.GetCustomAttribute<RequirePageAttribute>()!.Page);

        var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.Equal(9, actions.Length);
        Assert.All(actions, a =>
        {
            Assert.NotNull(a.GetCustomAttribute<HttpGetAttribute>());
            Assert.Null(a.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.Null(a.GetCustomAttribute<AuthorizeAttribute>()); // the owner wants no second access inside the page
        });
    }
}
