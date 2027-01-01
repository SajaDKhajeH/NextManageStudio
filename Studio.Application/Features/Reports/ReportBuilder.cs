using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.StaffPay;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Reports;

/// <summary>What every section is asked with.</summary>
/// <param name="Against">The period to compare with; null = no comparison.</param>
public sealed record ReportAsk(ReportScope Scope, ReportPeriod Against)
{
    public ReportScope AgainstScope => Against == null ? null : Scope with { Period = Against };
}

/// <summary>
/// Puts the sections of the management reports together from <see cref="IReportReader"/>. A figure and the list behind it come from
/// the same query, or from the same facts, so they can never disagree.
/// </summary>
public sealed class ReportBuilder(IReportReader reader, IStaffPayStore staffPay, IStudioUnitOfWork uow, ICurrentTenantService tenant)
{
    private readonly string _today = ReportRules.Today();
    private bool? _isToman;

    public async Task<bool> IsTomanAsync(CancellationToken ct)
        => _isToman ??= await CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct);

    public async Task<string> CurrencyAsync(CancellationToken ct) => CustomerBalanceRules.CurrencyLabel(await IsTomanAsync(ct));

    private async Task<ReportHeaderDto> HeaderAsync(ReportAsk ask, CancellationToken ct)
        => new(ask.Scope.Period.From, ask.Scope.Period.To, ask.Against?.From, ask.Against?.To, _today, await CurrencyAsync(ct));

    public async Task<ReportOptionsDto> OptionsAsync(CancellationToken ct)
    {
        var (now, first) = (int.Parse(_today[..4]), StaffPayText.Day(await reader.FirstDayAsync(ct)));
        // A mistyped year must not fill the list of years.
        var year = first == null ? now : Math.Clamp(int.Parse(first[..4]), now - 10, now);
        return new ReportOptionsDto(_today, year, await CurrencyAsync(ct), await reader.LocationsAsync(ct));
    }

    #region Sections

    public async Task<ReportSummaryDto> SummaryAsync(ReportAsk ask, CancellationToken ct)
    {
        var (scope, before) = (ask.Scope, ask.AgainstScope);
        var overdue = await reader.OverdueAsync(_today, scope.LocationId, ct);
        var debt = await reader.DebtAsync(ct);
        var late = (await reader.ChequesAsync(scope, _today, ct)).Single(x => x.Key == "late");
        var profits = await ProfitsAsync(ask, ct);
        var projects = await reader.ProjectCountsAsync(scope, ct);
        var projectsBefore = before == null ? null : await reader.ProjectCountsAsync(before, ct);
        var appointments = await reader.AppointmentsAsync(scope, _today, ct);
        var appointmentsBefore = before == null ? null : await reader.AppointmentsAsync(before, _today, ct);
        var returns = await reader.ReturnsAsync(scope, ct);
        // The chart ends with the period, or with this month when the period goes past it.
        var last = scope.Period.UpTo(_today)?.To ?? _today;
        return new ReportSummaryDto(await HeaderAsync(ask, ct), await MoneyAsync(ask, ct),
            await reader.MonthsAsync(ReportPeriod.MonthsUntil(last, ReportRules.ChartMonths), scope.LocationId, ct), Works(overdue),
            debt.Count, debt.Sum, late.Count, late.Sum, Figure(profits.Now.Sum(x => x.Profit), profits.Before?.Sum(x => x.Profit)), profits.Now.Count(x => x.Missing.Count > 0),
            Figure(projects.New, projectsBefore?.New), projects.Finished, Figure(appointments.Done, appointmentsBefore?.Done), appointments.Canceled,
            returns.Count, returns.Count(x => x.IsCorrection));
    }

    public async Task<ReportFinanceDto> FinanceAsync(ReportAsk ask, CancellationToken ct)
    {
        var debt = await reader.DebtAsync(ct);
        var debtors = await reader.RowsAsync(new ReportListRequest(ReportList.Debtors, ask.Scope, null, null, 0, ReportRules.TopRows), _today, ct);
        return new ReportFinanceDto(await HeaderAsync(ask, ct), await MoneyAsync(ask, ct), await reader.ReceiptMethodsAsync(ask.Scope, ct), await reader.ExpenseTypesAsync(ask.Scope, ct),
            debtors.Items, debt.Count, debt.Sum, await reader.ChequesAsync(ask.Scope, _today, ct));
    }

    public async Task<ReportProjectsDto> ProjectsAsync(ReportAsk ask, CancellationToken ct)
    {
        var (scope, before) = (ask.Scope, ask.AgainstScope);
        var counts = await reader.ProjectCountsAsync(scope, ct);
        var countsBefore = before == null ? null : await reader.ProjectCountsAsync(before, ct);
        var profits = await ProfitsAsync(ask, ct);
        var returns = await reader.ReturnsAsync(scope, ct);
        var overdue = await reader.OverdueAsync(_today, scope.LocationId, ct);
        return new ReportProjectsDto(await HeaderAsync(ask, ct), Figure(counts.New, countsBefore?.New), Figure(counts.Finished, countsBefore?.Finished),
            await reader.ActiveProjectsAsync(scope.LocationId, ct), Figure(counts.Failed, countsBefore?.Failed),
            Figure(profits.Now.Sum(x => x.Profit), profits.Before?.Sum(x => x.Profit)), profits.Now.Count(x => x.Missing.Count > 0), profits.WagesFrom,
            await reader.InvoicesWithoutProjectAsync(scope, ct),
            [.. profits.Now.GroupBy(x => x.Facts.Type ?? ReportRules.NotSet).Select(g => Total(g.Key, [.. g])).OrderByDescending(x => x.Profit).ThenBy(x => x.Title, StringComparer.Ordinal)],
            Total("جمع", profits.Now), [.. profits.Now.Select(ToDto)],
            [.. Kinds.Select(k => new ReportReturnsDto(((byte)k).ToString(), KindTitle(k), returns.Count(x => x.Kind == k), returns.Count(x => x.Kind == k && x.IsCorrection)))],
            await RowsAsync(returns.Take(ReportRules.TopRows), ct), ReportRules.ReturnsRecordedSince, await RowsAsync(overdue.Take(ReportRules.TopRows), ct), overdue.Count,
            await reader.FailReasonsAsync(scope, ct));
    }

    public async Task<ReportAppointmentsDto> AppointmentsAsync(ReportAsk ask, CancellationToken ct)
    {
        var (scope, before) = (ask.Scope, ask.AgainstScope);
        var totals = await reader.AppointmentsAsync(scope, _today, ct);
        var totalsBefore = before == null ? null : await reader.AppointmentsAsync(before, _today, ct);
        // The days ahead are neither busy nor idle yet.
        var past = scope.Period.UpTo(_today);
        var halls = past == null ? [] : await reader.HallsAsync(scope with { Period = past }, ct);
        return new ReportAppointmentsDto(await HeaderAsync(ask, ct), Figure(totals.Done, totalsBefore?.Done), totals.Remaining, Figure(totals.BusyMinutes, totalsBefore?.BusyMinutes),
            halls.Sum(x => x.WorkMinutes), Figure(totals.Canceled, totalsBefore?.Canceled), totals.Done + totals.Remaining + totals.Canceled,
            Figure(await reader.NewCustomersAsync(scope, ct), before == null ? null : await reader.NewCustomersAsync(before, ct)), halls,
            await reader.CancelCausesAsync(scope, ct), await reader.BookingMethodsAsync(scope, ct), await reader.DiscoveryAsync(scope, ct));
    }

    public async Task<ReportStaffDto> StaffAsync(ReportAsk ask, CancellationToken ct)
    {
        var facts = await StaffFactsAsync(ask.Scope, ct);
        var ids = facts.Team.Select(x => x.UserId).Concat(facts.Bookings.Select(x => x.UserId)).Concat(facts.Returns.SelectMany(x => x.WorkerIds))
            .Concat(facts.Done.Concat(facts.Overdue).Where(x => x.UserId != null).Select(x => x.UserId.Value)).ToHashSet();
        var people = await reader.PeopleAsync(ids, ct);
        var result = ids.Where(people.ContainsKey).Select(id =>
        {
            var done = facts.Done.Where(x => x.UserId == id).ToLookup(x => x.Kind);
            var team = facts.Team.Where(x => x.UserId == id).ToList();
            var returns = facts.Returns.Where(x => x.WorkerIds.Contains(id)).ToList();
            return new ReportPersonDto(id, people[id].Name, people[id].Roles.Count > 0 ? people[id].Roles : [.. team.Select(x => x.RoleTitle).Distinct()],
                team.Select(x => x.TimeId).Distinct().Count(), done[ProjectWorkKind.Photo].Count(), done[ProjectWorkKind.Photo].Sum(x => x.Photos), done[ProjectWorkKind.Album].Count(),
                done[ProjectWorkKind.Video].Count(), facts.Bookings.Count(x => x.UserId == id), facts.Overdue.Count(x => x.UserId == id), returns.Count, returns.Count(x => x.IsCorrection));
        });
        return new ReportStaffDto(await HeaderAsync(ask, ct), [.. result.OrderByDescending(x => x.Times + x.Photos + x.Albums + x.Films).ThenByDescending(x => x.Appointments).ThenBy(x => x.Name, StringComparer.Ordinal)],
            facts.Overdue.Count(x => x.UserId == null), ReportRules.ReturnsRecordedSince);
    }

    private sealed record StaffFacts(List<TeamFact> Team, List<WorkFact> Done, List<BookingFact> Bookings, List<WorkFact> Overdue, List<ReturnFact> Returns);

    private async Task<StaffFacts> StaffFactsAsync(ReportScope scope, CancellationToken ct)
    {
        var past = scope.Period.UpTo(_today);
        var overdue = await reader.OverdueAsync(_today, scope.LocationId, ct);
        if (past == null)
            return new StaffFacts([], [], [], overdue, []);
        var until = scope with { Period = past };
        return new StaffFacts(await reader.TeamAsync(until, ct), await reader.DoneWorksAsync(until, ct), await reader.BookingsAsync(until, ct), overdue, await reader.ReturnsAsync(until, ct));
    }

    #endregion

    #region Money and profit

    private async Task<ReportMoneyDto> MoneyAsync(ReportAsk ask, CancellationToken ct)
    {
        var now = await reader.MoneyAsync(ask.Scope, ct);
        var before = ask.Against == null ? null : await reader.MoneyAsync(ask.AgainstScope, ct);
        return new ReportMoneyDto(Figure(now.Sales, before?.Sales), now.SalesCount, now.Tax, Figure(now.Received, before?.Received), Figure(now.Refunds, before?.Refunds), now.RefundCount,
            Figure(now.Expenses, before?.Expenses), Figure(now.Net, before?.Net));
    }

    private static ReportFigure Figure(decimal value, decimal? previous) => new(value, previous);

    private sealed record Profits(string WagesFrom, List<ProjectProfit> Now, List<ProjectProfit> Before);

    /// <summary>Newest project first.</summary>
    private async Task<Profits> ProfitsAsync(ReportAsk ask, CancellationToken ct)
    {
        var facts = await reader.ProfitAsync([ask.Scope.Period, ask.Against], ask.Scope.LocationId, await IsTomanAsync(ct), ct);
        var (from, calculator) = await CalculatorAsync(ct);
        List<ProjectProfit> Of(ReportPeriod p) => [.. facts.Where(x => string.CompareOrdinal(x.Day, p.From) >= 0 && string.CompareOrdinal(x.Day, p.To) <= 0)
            .OrderByDescending(x => x.Day, StringComparer.Ordinal).ThenByDescending(x => x.Id).Select(calculator.Calculate)];
        return new Profits(from, Of(ask.Scope.Period), ask.Against == null ? null : Of(ask.Against));
    }

    private async Task<(string From, ProjectProfitCalculator Calculator)> CalculatorAsync(CancellationToken ct)
    {
        var isToman = await IsTomanAsync(ct);
        var settings = await TenantFeatureStore.IsEnabledAsync(uow, TenantFeatureKeys.StaffPay, ct) ? await staffPay.SettingsAsync(ct) : null;
        var pay = settings == null ? new PayResult([], [], []) : PayCalculator.Calculate(await staffPay.WorldAsync(settings, isToman, _today, ct));
        var people = await reader.PeopleAsync([.. pay.Lines.Select(x => x.UserId).Concat(pay.Pending.Select(x => x.UserId)).Distinct()], ct);
        var roles = await uow.Roles.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Title, ct);
        return (settings?.StartDate, new ProjectProfitCalculator(settings?.StartDate, pay, x => people.GetValueOrDefault(x).Name, x => roles.GetValueOrDefault(x)));
    }

    public async Task<ReportProfitDetailDto> ProfitDetailAsync(long projectId, CancellationToken ct)
    {
        var facts = await reader.ProfitAsync(projectId, await IsTomanAsync(ct), ct);
        if (facts == null)
            return null;
        var profit = (await CalculatorAsync(ct)).Calculator.Calculate(facts);
        return new ReportProfitDetailDto(facts.Id, facts.Customer, facts.Code, facts.Type, facts.Day, facts.Invoiced, profit.Lines, profit.Costs, profit.Profit, profit.Missing, await CurrencyAsync(ct),
            facts.FamilyId);
    }

    private static ReportTypeProfitDto Total(string title, List<ProjectProfit> rows)
        => new(title, rows.Count, rows.Sum(x => x.Facts.Invoiced), rows.Sum(x => x.Sum(ProjectProfit.Wage)), rows.Sum(x => x.Sum(ProjectProfit.Tool)), rows.Sum(x => x.Sum(ProjectProfit.Expense)),
            rows.Sum(x => x.Profit));

    private static ReportProjectProfitDto ToDto(ProjectProfit x)
        => new(x.Facts.Id, x.Facts.Customer, x.Facts.Code, x.Facts.Type, x.Facts.Day, x.Facts.Invoiced, x.Costs, x.Profit, x.Missing.Count == 0, x.Facts.FamilyId);

    #endregion

    #region Lists

    private static readonly ProjectWorkKind[] Kinds = [ProjectWorkKind.Photo, ProjectWorkKind.Album, ProjectWorkKind.Video];

    private static string KindTitle(ProjectWorkKind kind) => kind switch { ProjectWorkKind.Photo => "عکس", ProjectWorkKind.Album => "آلبوم", _ => "فیلم" };

    private static List<ReportShareDto> Works(List<WorkFact> rows)
        => [.. Kinds.Select(k => new ReportShareDto(((byte)k).ToString(), KindTitle(k), rows.Count(x => x.Kind == k), rows.Count(x => x.Kind == k))).Where(x => x.Count > 0)];

    /// <summary>One page of the list behind a figure.</summary>
    public async Task<ReportRowsDto> ListAsync(ReportListRequest request, CancellationToken ct)
    {
        var kind = byte.TryParse(request.Key, out var k) ? (ProjectWorkKind)k : (ProjectWorkKind?)null;
        var person = long.TryParse(request.Key, out var id) ? id : 0;
        switch (request.List)
        {
            case ReportList.Overdue:
                return Page(request, await RowsAsync((await reader.OverdueAsync(_today, request.Scope.LocationId, ct)).Where(x => kind == null || x.Kind == kind), ct));
            case ReportList.Returns:
                return Page(request, await RowsAsync((await reader.ReturnsAsync(request.Scope, ct)).Where(x => kind == null || x.Kind == kind), ct));
            case ReportList.PersonOverdue:
                return Page(request, await RowsAsync((await reader.OverdueAsync(_today, request.Scope.LocationId, ct)).Where(x => (x.UserId ?? 0) == person), ct));
            case ReportList.PersonReturns:
                return Page(request, await RowsAsync((await reader.ReturnsAsync(request.Scope, ct)).Where(x => x.WorkerIds.Contains(person)), ct));
            case ReportList.PersonWorks:
                return Page(request, PersonWorks(await StaffFactsAsync(request.Scope, ct), person));
            case ReportList.IncompleteProjects:
                return Page(request, [.. (await ProfitsAsync(new ReportAsk(request.Scope, null), ct)).Now.Where(x => x.Missing.Count > 0).Select(x => new ReportRowDto
                {
                    Id = x.Facts.Id, ProjectId = x.Facts.Id, Name = x.Facts.Customer, FamilyId = x.Facts.FamilyId, Detail = string.Join(" ", x.Missing), Date = x.Facts.Day, Amount = x.Profit, Flag = true
                })]);
            default:
                return await reader.RowsAsync(request, _today, ct);
        }
    }

    private static List<ReportRowDto> PersonWorks(StaffFacts facts, long person)
        => [.. facts.Team.Where(x => x.UserId == person).DistinctBy(x => x.TimeId).Select(x => new ReportRowDto
            {
                Id = x.TimeId, ProjectId = x.ProjectId, Name = x.Customer, FamilyId = x.FamilyId, Detail = WithCode($"حضور در مراسم یا آتلیه، {x.RoleTitle}", x.Code), Date = x.Day
            })
            .Concat(facts.Done.Where(x => x.UserId == person).Select(x => new ReportRowDto
            {
                Id = x.Id, ProjectId = x.ProjectId, Name = x.Customer, FamilyId = x.FamilyId, Date = x.Day,
                Detail = WithCode(x.Kind == ProjectWorkKind.Photo && x.Photos > 0 ? $"طراحی عکس، {x.Photos} عکس انتخابی" : x.Kind == ProjectWorkKind.Photo ? "طراحی عکس"
                    : x.Kind == ProjectWorkKind.Album ? "طراحی آلبوم" : "تدوین فیلم", x.Code)
            }))
            .Concat(facts.Bookings.Where(x => x.UserId == person).Select(x => new ReportRowDto
            {
                Id = x.Id, ProjectId = x.ProjectId, Name = x.Customer, FamilyId = x.FamilyId, Detail = $"ثبت نوبت برای {x.Day}", Date = x.BookedOn
            }))
            .OrderByDescending(x => x.Date, StringComparer.Ordinal).ThenByDescending(x => x.Id)];

    private async Task<List<ReportRowDto>> RowsAsync(IEnumerable<WorkFact> works, CancellationToken ct)
    {
        var rows = works.ToList();
        var people = await reader.PeopleAsync([.. rows.Where(x => x.UserId != null).Select(x => x.UserId.Value).Distinct()], ct);
        return [.. rows.Select(x => new ReportRowDto
        {
            Id = x.Id, ProjectId = x.ProjectId, Name = x.Customer, FamilyId = x.FamilyId, Detail = WithCode(KindTitle(x.Kind), x.Code), Date = x.Day,
            Person = x.UserId == null ? "بدون مسئول" : people.GetValueOrDefault(x.UserId.Value).Name
        })];
    }

    private async Task<List<ReportRowDto>> RowsAsync(IEnumerable<ReturnFact> returns, CancellationToken ct)
    {
        var rows = returns.ToList();
        var people = await reader.PeopleAsync([.. rows.SelectMany(x => x.WorkerIds.Append(x.ById)).Distinct()], ct);
        return [.. rows.Select(x => new ReportRowDto
        {
            Id = x.Id, ProjectId = x.ProjectId, Name = x.Customer, FamilyId = x.FamilyId, Date = x.Day, Flag = x.IsCorrection,
            Detail = $"{KindTitle(x.Kind)}، از «{x.From}» به «{x.To}»" + (string.IsNullOrWhiteSpace(x.Reason) ? "" : $": {x.Reason}"),
            Person = string.Join("، ", x.WorkerIds.Select(id => people.GetValueOrDefault(id).Name).Where(n => !string.IsNullOrWhiteSpace(n)))
        })];
    }

    private static string WithCode(string text, string code) => string.IsNullOrWhiteSpace(code) ? text : $"{text}، کد {code}";

    private static ReportRowsDto Page(ReportListRequest request, List<ReportRowDto> rows)
    {
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            rows = [.. rows.Where(x => new[] { x.Name, x.Detail, x.Person }.Any(v => v?.Contains(search, StringComparison.OrdinalIgnoreCase) == true))];
        }
        return new ReportRowsDto([.. rows.Skip(request.Skip).Take(request.Take)], rows.Count, 0);
    }

    #endregion
}
