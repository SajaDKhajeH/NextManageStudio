using Studio.Application.Features.StaffPay;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Enums;
using StaffRole = Studio.Domain.Enums.Roles;

namespace Studio.Application.Features.Reports;

/// <summary>A person on the team of a project time. <paramref name="Fee"/> is what was typed; zero = nothing.</summary>
public sealed record ProfitTeamRow(string Day, byte RoleId, string RoleTitle, string Person, decimal Fee, bool NoPay);
public sealed record ProfitEquipment(string Title, decimal Cost);
public sealed record ProfitExpense(string Title, string Day, string Description, decimal Price);

/// <summary>What is recorded about one project's money, in the studio's current unit.</summary>
public sealed record ProfitFacts
{
    public long Id { get; init; }
    public string Customer { get; init; }
    public long FamilyId { get; init; }
    public string Code { get; init; }
    /// <summary>The leading project type; null = none.</summary>
    public string Type { get; init; }
    /// <summary>Day of its first invoice: the period the project's profit belongs to.</summary>
    public string Day { get; init; }
    /// <summary>Its invoices after discount, without tax.</summary>
    public decimal Invoiced { get; init; }
    public IReadOnlyList<ProfitTeamRow> Team { get; init; } = [];
    public IReadOnlyList<ProfitEquipment> Equipment { get; init; } = [];
    public IReadOnlyList<ProfitExpense> Expenses { get; init; } = [];
    public bool HasAlbum { get; init; }
}

public sealed record ProjectProfit(ProfitFacts Facts, List<ReportCostLineDto> Lines, List<string> Missing)
{
    public const string Wage = "wage", Tool = "equipment", Expense = "expense";
    public decimal Sum(string kind) => Lines.Where(x => x.Kind == kind).Sum(x => x.Amount);
    public decimal Costs => Lines.Sum(x => x.Amount);
    public decimal Profit => Facts.Invoiced - Costs;
}

/// <summary>
/// Profit of a project: its invoices less the wages, the equipment and the expenses linked to it. Rent and fixed salaries belong
/// to no project and are not in it. Pure. A cost that is known to be missing is told in words and never taken for zero.
/// </summary>
public sealed class ProjectProfitCalculator
{
    private readonly string _wagesFrom;
    private readonly ILookup<long, PayLine> _lines;
    private readonly ILookup<long, PayPending> _pending;
    private readonly ILookup<long, PayIssue> _issues;
    private readonly Func<long, string> _person;
    private readonly Func<byte, string> _role;

    /// <param name="wagesFrom">First day of staff pay; null = not used.</param>
    /// <param name="pay">Its result for all work since that day.</param>
    public ProjectProfitCalculator(string wagesFrom, PayResult pay, Func<long, string> person, Func<byte, string> role)
    {
        (_wagesFrom, _person, _role) = (wagesFrom, person, role);
        _lines = pay.Lines.Where(x => x.Work.ProjectId != null).ToLookup(x => x.Work.ProjectId.Value);
        _pending = pay.Pending.Where(x => x.Work.ProjectId != null).ToLookup(x => x.Work.ProjectId.Value);
        _issues = pay.Issues.Where(x => x.Work.ProjectId != null).ToLookup(x => x.Work.ProjectId.Value);
    }

    public ProjectProfit Calculate(ProfitFacts project)
    {
        var lines = new List<ReportCostLineDto>();
        var missing = new List<string>();

        foreach (var row in project.Team.Where(x => !ByRates(x)))
        {
            if (row.NoPay)
                continue;
            if (row.Fee > 0)
                lines.Add(Wage(row.RoleTitle, row.Person, "نوشته‌شده در پروژه", row.Fee));
            else if (!StaffPayCatalog.TeamPayIsTypedOnly((StaffRole)row.RoleId))
                missing.Add($"برای {row.RoleTitle} دستمزدی نوشته نشده است.");
        }
        foreach (var group in _lines[project.Id].Where(x => x.Amount != 0).GroupBy(x => (x.UserId, x.Work.RoleId, x.Work.Work, Typed: x.Kind == PayLineKind.Typed)))
            lines.Add(Wage(Title(group.Key.RoleId, group.Key.Work), _person(group.Key.UserId), group.Key.Typed ? "مبلغ دستی" : "از نرخ‌های حقوق", group.Sum(x => x.Amount)));
        // Counted now, although not certain: otherwise the profit of a project would shrink as its work goes on.
        foreach (var group in _pending[project.Id].Where(x => x.Estimate > 0).GroupBy(x => (x.UserId, x.Work.RoleId, x.Work.Work)))
            lines.Add(Wage(Title(group.Key.RoleId, group.Key.Work), _person(group.Key.UserId), "هنوز قطعی نشده", group.Sum(x => x.Estimate.Value), true));
        missing.AddRange(_pending[project.Id].Where(x => x.Estimate == null && x.Reason != PayPendingReason.NoInvoice)
            .Select(x => $"دستمزد {Title(x.Work.RoleId, x.Work.Work)} هنوز معلوم نیست، چون مقدار کار وارد نشده است."));
        missing.AddRange(_issues[project.Id].Select(Describe).Where(x => x != null));

        foreach (var item in project.Equipment)
        {
            if (item.Cost > 0)
                lines.Add(new ReportCostLineDto(ProjectProfit.Tool, "تجهیزات", item.Title, item.Cost, false));
            else
                missing.Add($"مبلغ تجهیزات «{item.Title}» خالی است.");
        }
        lines.AddRange(project.Expenses.Select(x => new ReportCostLineDto(ProjectProfit.Expense, x.Title,
            string.IsNullOrWhiteSpace(x.Description) ? $"از هزینه‌ها، {x.Day}" : $"از هزینه‌ها، {x.Day}، {x.Description}", x.Price, false)));
        if (project.HasAlbum && project.Expenses.Count == 0)
            missing.Add("این پروژه آلبوم دارد، ولی هزینهٔ چاپی به آن وصل نشده است.");
        // Nobody works for nothing by accident: an empty project is unfinished typing, unless "no pay" says it is meant.
        if (lines.Count == 0 && missing.Count == 0 && !project.Team.Any(x => x.NoPay))
            missing.Add("هیچ هزینه‌ای برای این پروژه ثبت نشده است.");

        return new ProjectProfit(project, lines, [.. missing.Distinct()]);
    }

    /// <summary>Staff pay already speaks for this row, typed amounts included.</summary>
    private bool ByRates(ProfitTeamRow row)
        => _wagesFrom != null && string.CompareOrdinal(row.Day, _wagesFrom) >= 0 && StaffPayCatalog.TeamWork((StaffRole)row.RoleId) != null;

    private static ReportCostLineDto Wage(string title, string person, string source, decimal amount, bool expected = false)
        => new(ProjectProfit.Wage, title, string.IsNullOrWhiteSpace(person) ? source : $"{person}، {source}", amount, expected);

    private string Title(byte roleId, StaffPayWork work) => work switch
    {
        StaffPayWork.Photo => "طراحی عکس",
        StaffPayWork.Album => "طراحی آلبوم",
        StaffPayWork.Video => "تدوین فیلم",
        _ => _role(roleId)
    };

    private string Describe(PayIssue issue)
    {
        var title = Title(issue.Work.RoleId, issue.Work.Work);
        return issue.Code switch
        {
            PayIssueCode.NoRule => $"برای {title} نرخی ثبت نشده است.",
            PayIssueCode.NoPhotoCount => $"تعداد عکس انتخابی برای {title} وارد نشده است.",
            PayIssueCode.NoSheetCount => $"تعداد برگ آلبوم برای {title} وارد نشده است.",
            PayIssueCode.NoFilmLength => $"طول فیلم برای {title} وارد نشده است.",
            PayIssueCode.NoPerson => $"مسئول {title} مشخص نیست.",
            PayIssueCode.FailedHalfDone => $"پروژه ناموفق شده و دستمزد کار نیمه‌تمام {title} مشخص نشده است.",
            _ => null
        };
    }
}
