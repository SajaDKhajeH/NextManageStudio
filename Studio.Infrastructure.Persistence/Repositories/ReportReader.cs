using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Reports;
using Studio.Application.Features.StaffPay;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IReportReader"/>
/// <remarks>
/// Shares the request's <see cref="StudioDbContext"/>, so the tenant and soft-delete filters apply; never saves. Names of people are
/// read apart (<see cref="PeopleAsync"/>): somebody who left is filtered out of a join, and the row would vanish with them.
/// </remarks>
public sealed partial class ReportReader(StudioDbContext db) : IReportReader
{
    private static readonly PayRegards[] ReceiptRegards = [PayRegards.CustomerPay, PayRegards.ScheduleDeposit];
    private static readonly ProjectWorkKind[] Kinds = [ProjectWorkKind.Photo, ProjectWorkKind.Album, ProjectWorkKind.Video];

    public Task<List<ReportOptionDto>> LocationsAsync(CancellationToken ct)
        => db.Set<Item>().AsNoTracking().Where(x => x.CategoryId == (short)Categories.Location).OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .Select(x => new ReportOptionDto(x.Id, x.Title)).ToListAsync(ct);

    public async Task<string> FirstDayAsync(CancellationToken ct)
    {
        string[] days =
        [
            await db.Set<Invoice>().MinAsync(x => x.Date, ct),
            await db.Set<Transaction>().MinAsync(x => x.Date, ct),
            await db.Set<Schedule>().MinAsync(x => x.Date, ct)
        ];
        return days.Where(x => !string.IsNullOrWhiteSpace(x)).Min(StringComparer.Ordinal);
    }

    #region What a period and location cover

    private IQueryable<Invoice> Invoices(ReportScope s)
    {
        var (from, to, at) = (s.Period.From, s.Period.To, s.LocationId);
        var rows = db.Set<Invoice>().AsNoTracking().Where(x => !x.IsArchive && x.Date.CompareTo(from) >= 0 && x.Date.CompareTo(to) <= 0);
        return at == null ? rows : rows.Where(x => x.Project.ProjectTimes.Any(t => t.LocationId == at)
            || db.Set<Schedule>().Any(v => v.InvoiceId == x.Id && v.LocationId == at));
    }

    /// <summary>Money received. A bounced cheque takes its payment back with a negative row, so the sum is right as it is.</summary>
    private IQueryable<Transaction> Receipts(ReportScope s)
        => OfLocation(db.Set<Transaction>().AsNoTracking().Where(x => ReceiptRegards.Contains(x.PayRegard) && x.BesPrice - x.BedPrice != 0), s);

    private IQueryable<Transaction> Refunds(ReportScope s)
        => OfLocation(db.Set<Transaction>().AsNoTracking().Where(x => x.PayRegard == PayRegards.CreditRefund), s);

    private static IQueryable<Transaction> OfLocation(IQueryable<Transaction> rows, ReportScope s)
    {
        var (from, to, at) = (s.Period.From, s.Period.To, s.LocationId);
        rows = rows.Where(x => x.Date.CompareTo(from) >= 0 && x.Date.CompareTo(to) <= 0);
        return at == null ? rows : rows.Where(x => x.Schedule.LocationId == at || x.Project.ProjectTimes.Any(t => t.LocationId == at)
            || x.Invoice.Project.ProjectTimes.Any(t => t.LocationId == at));
    }

    private IQueryable<Cost> Costs(ReportScope s)
    {
        var (from, to, at) = (s.Period.From, s.Period.To, s.LocationId);
        var rows = db.Set<Cost>().AsNoTracking().Where(x => x.Date.CompareTo(from) >= 0 && x.Date.CompareTo(to) <= 0);
        return at == null ? rows : rows.Where(x => x.Project.ProjectTimes.Any(t => t.LocationId == at));
    }

    private IQueryable<Schedule> Appointments(ReportScope s)
    {
        var (from, to, at) = (s.Period.From, s.Period.To, s.LocationId);
        var rows = db.Set<Schedule>().AsNoTracking().Where(x => x.Date.CompareTo(from) >= 0 && x.Date.CompareTo(to) <= 0);
        return at == null ? rows : rows.Where(x => x.LocationId == at);
    }

    private IQueryable<Project> Projects(long? at)
    {
        var rows = db.Set<Project>().AsNoTracking();
        return at == null ? rows : rows.Where(x => x.ProjectTimes.Any(t => t.LocationId == at));
    }

    private IQueryable<Project> NewProjects(ReportScope s)
    {
        var (from, to) = (s.Period.LocalFrom, s.Period.LocalToExclusive);
        return Projects(s.LocationId).Where(x => x.CreationTime >= from && x.CreationTime < to);
    }

    private IQueryable<Project> ActiveProjects(long? at)
        => Projects(at).Where(x => !x.IsFailed && x.Status.StepKey != ProjectStatuses.SuccessFinished && x.Status.StepKey != ProjectStatuses.FailedFinished);

    /// <summary>Projects that stand in their last status since a day of the period. Older ones without a recorded move use the last change of the row.</summary>
    private IQueryable<Project> EndedProjects(ReportScope s, bool failed)
    {
        var step = failed ? ProjectStatuses.FailedFinished : ProjectStatuses.SuccessFinished;
        var (from, to, localFrom, localTo) = (s.Period.UtcFrom, s.Period.UtcToExclusive, s.Period.LocalFrom, s.Period.LocalToExclusive);
        return Projects(s.LocationId).Where(x => x.IsFailed == failed && (failed || x.Status.StepKey == step))
            .Where(x => db.Set<ProductionTransition>().Any(t => t.ProjectId == x.Id && t.Kind == ProductionTransitionKind.ProjectStatus && t.ToId == x.StatusId)
                ? db.Set<ProductionTransition>().Where(t => t.ProjectId == x.Id && t.Kind == ProductionTransitionKind.ProjectStatus && t.ToId == x.StatusId)
                      .Max(t => t.EnteredAtUtc) >= from
                  && db.Set<ProductionTransition>().Where(t => t.ProjectId == x.Id && t.Kind == ProductionTransitionKind.ProjectStatus && t.ToId == x.StatusId)
                      .Max(t => t.EnteredAtUtc) < to
                : x.LastStepChangeTime >= localFrom && x.LastStepChangeTime < localTo);
    }

    private IQueryable<Family> NewFamilies(ReportScope s)
    {
        var (from, to, at) = (s.Period.LocalFrom, s.Period.LocalToExclusive, s.LocationId);
        var rows = db.Set<Family>().AsNoTracking().Where(x => x.CreationTime >= from && x.CreationTime < to);
        return at == null ? rows : rows.Where(x => db.Set<Schedule>().Any(v => v.FamilyId == x.Id && v.LocationId == at)
            || db.Set<Project>().Any(p => p.FamilyId == x.Id && p.ProjectTimes.Any(t => t.LocationId == at)));
    }

    #endregion

    #region Money

    public async Task<MoneyFacts> MoneyAsync(ReportScope scope, CancellationToken ct)
    {
        var sales = await Invoices(scope).GroupBy(_ => 1)
            .Select(g => new { Sum = g.Sum(x => x.SumPrice - x.SumDiscount), Tax = g.Sum(x => x.TaxPrice), Count = g.Count() }).SingleOrDefaultAsync(ct);
        var received = await Receipts(scope).SumAsync(x => x.BesPrice - x.BedPrice, ct);
        var refunds = await Refunds(scope).GroupBy(_ => 1).Select(g => new { Sum = g.Sum(x => x.BedPrice - x.BesPrice), Count = g.Count() }).SingleOrDefaultAsync(ct);
        var expenses = await Costs(scope).SumAsync(x => x.Price, ct);
        return new MoneyFacts(sales?.Sum ?? 0, sales?.Count ?? 0, sales?.Tax ?? 0, received, refunds?.Sum ?? 0, refunds?.Count ?? 0, expenses);
    }

    public Task<int> InvoicesWithoutProjectAsync(ReportScope scope, CancellationToken ct) => Invoices(scope).CountAsync(x => x.ProjectId == null, ct);

    public async Task<List<ReportMonthDto>> MonthsAsync(IReadOnlyList<string> months, long? locationId, CancellationToken ct)
    {
        var scope = new ReportScope(new ReportPeriod($"{months[0]}/01", $"{months[^1]}/31"), locationId);
        var sales = await Invoices(scope).GroupBy(x => x.Date.Substring(0, 7)).Select(g => new { g.Key, Sum = g.Sum(x => x.SumPrice - x.SumDiscount) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
        var received = await Receipts(scope).GroupBy(x => x.Date.Substring(0, 7)).Select(g => new { g.Key, Sum = g.Sum(x => x.BesPrice - x.BedPrice) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
        return [.. months.Select(x => new ReportMonthDto(x, sales.GetValueOrDefault(x), received.GetValueOrDefault(x)))];
    }

    public async Task<List<ReportShareDto>> ReceiptMethodsAsync(ReportScope scope, CancellationToken ct)
        => Shares(await Receipts(scope).GroupBy(x => new { x.PayTypeId, x.PayType.Title, Online = x.OnlinePaymentId != null && x.PayTypeId == null })
            .Select(g => new Share { Id = g.Key.PayTypeId, Title = g.Key.Title, Online = g.Key.Online, Sum = g.Sum(x => x.BesPrice - x.BedPrice), Count = g.Count() }).ToListAsync(ct));

    public async Task<List<ReportShareDto>> ExpenseTypesAsync(ReportScope scope, CancellationToken ct)
        => Shares(await Costs(scope).GroupBy(x => new { x.ExpenseTypeId, x.ExpenseType.Title })
            .Select(g => new Share { Id = g.Key.ExpenseTypeId, Title = g.Key.Title, Sum = g.Sum(x => x.Price), Count = g.Count() }).ToListAsync(ct));

    /// <summary>One group of a breakdown as the database returns it.</summary>
    private sealed class Share
    {
        public long? Id { get; set; }
        public string Title { get; set; }
        public bool Online { get; set; }
        public decimal Sum { get; set; }
        public int Count { get; set; }
    }

    private const string Online = "online", None = "none";

    private static List<ReportShareDto> Shares(List<Share> rows)
        => [.. rows.Select(x => new ReportShareDto(x.Online ? Online : x.Id?.ToString() ?? None, x.Online ? "آنلاین" : x.Title ?? ReportRules.NotSet, x.Sum, x.Count))
            .OrderByDescending(x => x.Value).ThenBy(x => x.Label, StringComparer.Ordinal)];

    /// <summary>The same for breakdowns that count rows.</summary>
    private static async Task<List<ReportShareDto>> CountsAsync(IQueryable<Share> rows, CancellationToken ct)
        => [.. (await rows.ToListAsync(ct)).GroupBy(x => (x.Id, x.Title)).Select(g => new ReportShareDto(g.Key.Id?.ToString() ?? None, g.Key.Title ?? ReportRules.NotSet, g.Sum(x => x.Count), g.Sum(x => x.Count)))
            .OrderByDescending(x => x.Value).ThenBy(x => x.Label, StringComparer.Ordinal)];

    private sealed class Debtor
    {
        public long FamilyId { get; set; }
        public decimal Debt { get; set; }
    }

    /// <summary>The same balance as «بدهکاران و بستانکاران»: everything billed less everything paid, per family.</summary>
    private IQueryable<Debtor> Debtors()
        => db.Set<Transaction>().AsNoTracking().GroupBy(x => x.FamilyId)
            .Select(g => new Debtor { FamilyId = g.Key, Debt = g.Sum(x => x.BedPrice - x.BesPrice) })
            .Where(x => x.Debt > 0 && db.Set<Family>().Any(f => f.Id == x.FamilyId));

    public async Task<(int Count, decimal Sum)> DebtAsync(CancellationToken ct)
        => (await Debtors().CountAsync(ct), await Debtors().SumAsync(x => x.Debt, ct));

    private const string Waiting = "waiting", Late = "late", Cleared = "cleared", Bounced = "bounced";

    private IQueryable<Cheque> Cheques(ReportScope s, string key, string today)
    {
        var (from, to, at) = (s.Period.From, s.Period.To, s.LocationId);
        var rows = db.Set<Cheque>().AsNoTracking();
        if (at != null)
            rows = rows.Where(x => x.Schedule.LocationId == at || x.Project.ProjectTimes.Any(t => t.LocationId == at) || x.Invoice.Project.ProjectTimes.Any(t => t.LocationId == at));
        return key switch
        {
            Waiting => rows.Where(x => x.Status == ChequeStatuses.Pending && x.DueDate.CompareTo(today) >= 0),
            Late => rows.Where(x => x.Status == ChequeStatuses.Pending && x.DueDate.CompareTo(today) < 0),
            Cleared => rows.Where(x => x.Status == ChequeStatuses.Cleared && x.ClearedDate.CompareTo(from) >= 0 && x.ClearedDate.CompareTo(to) <= 0),
            Bounced => rows.Where(x => x.Status == ChequeStatuses.Bounced),
            _ => rows
        };
    }

    public async Task<List<ReportChequesDto>> ChequesAsync(ReportScope scope, string today, CancellationToken ct)
    {
        var result = new List<ReportChequesDto>();
        foreach (var (key, label) in new[] { (Waiting, "در انتظار وصول"), (Late, "سررسیدگذشته"), (Cleared, "پاس‌شده در این بازه"), (Bounced, "برگشت‌خورده") })
        {
            var rows = Cheques(scope, key, today);
            result.Add(new ReportChequesDto(key, label, await rows.CountAsync(ct), await rows.SumAsync(x => x.Amount, ct)));
        }
        return result;
    }

    #endregion

    #region Projects

    public async Task<ProjectCounts> ProjectCountsAsync(ReportScope scope, CancellationToken ct)
        => new(await NewProjects(scope).CountAsync(ct), await EndedProjects(scope, false).CountAsync(ct), await EndedProjects(scope, true).CountAsync(ct));

    public Task<int> ActiveProjectsAsync(long? locationId, CancellationToken ct) => ActiveProjects(locationId).CountAsync(ct);

    public Task<List<ReportShareDto>> FailReasonsAsync(ReportScope scope, CancellationToken ct)
        => CountsAsync(EndedProjects(scope, true).GroupBy(x => new { x.FailedReasonId, x.FailedReason.Title })
            .Select(g => new Share { Id = g.Key.FailedReasonId, Title = g.Key.Title, Count = g.Count() }), ct);

    private sealed class WorkRow
    {
        public long Id { get; set; }
        public long ProjectId { get; set; }
        public long LocationId { get; set; }
        public long? UserId { get; set; }
        public string Due { get; set; }
        public DateTime? DoneAtUtc { get; set; }
        public int? Photos { get; set; }
    }

    private IQueryable<WorkRow> Works(ProjectWorkKind kind) => kind switch
    {
        ProjectWorkKind.Photo => db.Set<ProjectPhoto>().AsNoTracking().Where(x => x.ProjectTime.PhotosActive).Select(x => new WorkRow
        {
            Id = x.Id, ProjectId = x.ProjectTime.ProjectId, LocationId = x.ProjectTime.LocationId, UserId = x.DesignerId, Due = x.DeliveryDate, DoneAtUtc = x.DoneAtUtc, Photos = x.SelectCount
        }),
        ProjectWorkKind.Album => db.Set<ProjectAlbum>().AsNoTracking().Where(x => x.ProjectTime.AlbumActive).Select(x => new WorkRow
        {
            Id = x.Id, ProjectId = x.ProjectTime.ProjectId, LocationId = x.ProjectTime.LocationId, UserId = x.DesignerId, Due = x.DeliveryDate, DoneAtUtc = x.DoneAtUtc, Photos = null
        }),
        _ => db.Set<ProjectVideo>().AsNoTracking().Where(x => x.ProjectTime.VideosActive).Select(x => new WorkRow
        {
            Id = x.Id, ProjectId = x.ProjectTime.ProjectId, LocationId = x.ProjectTime.LocationId, UserId = x.EditorId, Due = x.DeliveryDate, DoneAtUtc = x.DoneAtUtc, Photos = null
        })
    };

    private static ProductionTransitionKind Board(ProjectWorkKind kind) => kind switch
    {
        ProjectWorkKind.Photo => ProductionTransitionKind.PhotoStage,
        ProjectWorkKind.Album => ProductionTransitionKind.AlbumStage,
        _ => ProductionTransitionKind.VideoStage
    };

    /// <summary>The steps at which each kind of work is over: the one chosen for staff pay and those after it, else the last step of the board.</summary>
    private async Task<Dictionary<ProjectWorkKind, List<long>>> DoneStepsAsync(CancellationToken ct)
    {
        short[] categories = [(short)Categories.DesignerSteps, (short)Categories.EditorSteps, (short)Categories.AlbumSteps];
        var steps = await db.Set<Item>().AsNoTracking().Where(x => categories.Contains(x.CategoryId)).Select(x => new { x.Id, x.CategoryId, x.Priority, x.Active }).ToListAsync(ct);
        var settings = await db.Set<StaffPaySettings>().AsNoTracking().SingleOrDefaultAsync(ct);
        List<long> From(Categories category, long? chosen)
        {
            var mine = steps.Where(x => x.CategoryId == (short)category).ToList();
            var first = mine.FirstOrDefault(x => x.Id == chosen)?.Priority ?? mine.Where(x => x.Active).Select(x => (short?)x.Priority).Max();
            return first == null ? [] : [.. mine.Where(x => x.Priority >= first).Select(x => x.Id)];
        }
        return new()
        {
            [ProjectWorkKind.Photo] = From(Categories.DesignerSteps, settings?.PhotoDoneStepId),
            [ProjectWorkKind.Video] = From(Categories.EditorSteps, settings?.VideoDoneStepId),
            [ProjectWorkKind.Album] = From(Categories.AlbumSteps, settings?.AlbumDoneStepId)
        };
    }

    public async Task<List<WorkFact>> OverdueAsync(string today, long? locationId, CancellationToken ct)
    {
        var doneSteps = await DoneStepsAsync(ct);
        var result = new List<WorkFact>();
        foreach (var kind in Kinds)
        {
            var done = doneSteps[kind];
            var rows = await Works(kind).Where(x => x.DoneAtUtc == null && x.Due != null && x.Due != "" && x.Due.CompareTo(today) < 0 && (locationId == null || x.LocationId == locationId))
                .Join(ActiveProjects(null), x => x.ProjectId, p => p.Id, (x, p) => new
                {
                    x.Id, x.ProjectId, x.UserId, x.Due, x.Photos, Customer = p.Family.Title, p.FamilyId, p.Code,
                    Step = kind == ProjectWorkKind.Photo ? p.DesignerStepId : kind == ProjectWorkKind.Album ? p.AlbumDesignerStepId : p.EditorStepId
                })
                .Where(x => x.Step == null || !done.Contains(x.Step.Value)).ToListAsync(ct);
            result.AddRange(rows.Select(x => new WorkFact(kind, x.Id, x.ProjectId, x.Customer, x.Code, x.UserId, x.Due.Trim(), x.Photos ?? 0, x.FamilyId)));
        }
        return [.. result.OrderBy(x => x.Day, StringComparer.Ordinal).ThenBy(x => x.ProjectId).ThenBy(x => x.Kind)];
    }

    public async Task<List<WorkFact>> DoneWorksAsync(ReportScope scope, CancellationToken ct)
    {
        var doneSteps = await DoneStepsAsync(ct);
        var (from, to, at) = (scope.Period.UtcFrom, scope.Period.UtcToExclusive, scope.LocationId);
        var moves = db.Set<ProductionTransition>().AsNoTracking();
        var result = new List<WorkFact>();
        foreach (var kind in Kinds)
        {
            var (done, board) = (doneSteps[kind], Board(kind));
            var rows = await Works(kind).Where(x => at == null || x.LocationId == at)
                .Join(db.Set<Project>(), x => x.ProjectId, p => p.Id, (x, p) => new { x, p, Step = kind == ProjectWorkKind.Photo ? p.DesignerStepId : kind == ProjectWorkKind.Album ? p.AlbumDesignerStepId : p.EditorStepId })
                .Select(v => new
                {
                    v.x.Id, v.x.ProjectId, v.x.UserId, v.x.Photos, Customer = v.p.Family.Title, v.p.FamilyId, v.p.Code,
                    // The work's own mark; else when the project came to the end of that board; else when it was finished.
                    At = v.x.DoneAtUtc
                        ?? (v.Step != null && done.Contains(v.Step.Value)
                            ? moves.Where(t => t.ProjectId == v.p.Id && t.Kind == board && t.ToId != null && done.Contains(t.ToId.Value)).Max(t => (DateTime?)t.EnteredAtUtc) : null)
                        ?? (v.p.Status.StepKey == ProjectStatuses.SuccessFinished
                            ? moves.Where(t => t.ProjectId == v.p.Id && t.Kind == ProductionTransitionKind.ProjectStatus && t.ToId == v.p.StatusId).Max(t => (DateTime?)t.EnteredAtUtc) : null)
                })
                .Where(x => x.At >= from && x.At < to).ToListAsync(ct);
            result.AddRange(rows.Select(x => new WorkFact(kind, x.Id, x.ProjectId, x.Customer, x.Code, x.UserId, ExecutionRules.Day(x.At.Value), x.Photos ?? 0, x.FamilyId)));
        }
        return [.. result.OrderByDescending(x => x.Day, StringComparer.Ordinal).ThenByDescending(x => x.ProjectId).ThenBy(x => x.Kind)];
    }

    public async Task<List<ReturnFact>> ReturnsAsync(ReportScope scope, CancellationToken ct)
    {
        var (from, to, at) = (scope.Period.UtcFrom, scope.Period.UtcToExclusive, scope.LocationId);
        var boards = Kinds.Select(Board).ToList();
        var rows = await db.Set<ProjectReturn>().AsNoTracking()
            .Where(x => x.AtUtc >= from && x.AtUtc < to && boards.Contains(x.Kind) && (at == null || x.Project.ProjectTimes.Any(t => t.LocationId == at)))
            .OrderByDescending(x => x.AtUtc).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Kind, x.ProjectId, Customer = x.Project.Family.Title, x.Project.FamilyId, x.Project.Code, x.FromTitle, x.ToTitle, x.Reason, x.IsCorrection, x.AtUtc, x.CreatedById })
            .ToListAsync(ct);
        var workers = new Dictionary<(ProductionTransitionKind, long), List<long>>();
        foreach (var kind in Kinds)
        {
            var ids = rows.Where(x => x.Kind == Board(kind)).Select(x => x.ProjectId).Distinct().ToList();
            if (ids.Count == 0)
                continue;
            foreach (var group in (await Works(kind).Where(x => ids.Contains(x.ProjectId) && x.UserId != null).Select(x => new { x.ProjectId, x.UserId }).Distinct().ToListAsync(ct)).GroupBy(x => x.ProjectId))
                workers[(Board(kind), group.Key)] = [.. group.Select(x => x.UserId.Value)];
        }
        return [.. rows.Select(x => new ReturnFact(x.Id, Kinds.Single(k => Board(k) == x.Kind), x.ProjectId, x.Customer, x.Code, x.FromTitle, x.ToTitle, x.Reason, x.IsCorrection,
            ExecutionRules.Day(x.AtUtc), x.CreatedById, workers.GetValueOrDefault((x.Kind, x.ProjectId)) ?? [], x.FamilyId))];
    }

    #endregion

    #region Profit

    public async Task<List<ProfitFacts>> ProfitAsync(IReadOnlyList<ReportPeriod> periods, long? locationId, bool isToman, CancellationToken ct)
    {
        // A project counts once, on the day of its first invoice: with every invoice's month, one project would be in two reports.
        var first = db.Set<Invoice>().AsNoTracking().Where(x => !x.IsArchive && x.ProjectId != null).GroupBy(x => x.ProjectId.Value)
            .Select(g => new { ProjectId = g.Key, Day = g.Min(x => x.Date) });
        var ids = new HashSet<long>();
        foreach (var period in periods.Where(x => x != null))
        {
            var (from, to) = (period.From, period.To);
            ids.UnionWith(await first.Where(x => x.Day.CompareTo(from) >= 0 && x.Day.CompareTo(to) <= 0)
                .Join(Projects(locationId), x => x.ProjectId, p => p.Id, (x, p) => p.Id).ToListAsync(ct));
        }
        return await ProfitFactsAsync([.. ids], isToman, ct);
    }

    public async Task<ProfitFacts> ProfitAsync(long projectId, bool isToman, CancellationToken ct) => (await ProfitFactsAsync([projectId], isToman, ct)).SingleOrDefault();

    private async Task<List<ProfitFacts>> ProfitFactsAsync(List<long> ids, bool isToman, CancellationToken ct)
    {
        if (ids.Count == 0)
            return [];
        var projects = await db.Set<Project>().AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, Customer = x.Family.Title, x.FamilyId, x.Code }).ToListAsync(ct);
        var invoices = await db.Set<Invoice>().AsNoTracking().Where(x => !x.IsArchive && x.ProjectId != null && ids.Contains(x.ProjectId.Value)).GroupBy(x => x.ProjectId.Value)
            .Select(g => new { Id = g.Key, Day = g.Min(x => x.Date), Sum = g.Sum(x => x.SumPrice - x.SumDiscount) }).ToDictionaryAsync(x => x.Id, ct);
        var types = (await db.Set<ProjectProjectType>().AsNoTracking().Where(x => ids.Contains(x.ProjectId))
            .Join(db.Set<Item>(), x => x.ProjectTypeId, i => i.Id, (x, i) => new { x.ProjectId, i.Title, i.Priority, i.Id }).ToListAsync(ct))
            .OrderBy(x => x.Priority).ThenBy(x => x.Id).ToLookup(x => x.ProjectId, x => x.Title);
        var times = db.Set<ProjectTime>().AsNoTracking().Where(x => ids.Contains(x.ProjectId));
        var team = await db.Set<ProjectStaff>().AsNoTracking().Join(times.Where(x => x.StaffsActive), x => x.ProjectTimeId, t => t.Id, (x, t) => new { x, t.ProjectId, t.Date })
            .Join(db.Set<UserRole>().IgnoreQueryFilters().Where(r => r.TenantId == db.CurrentTenantId), v => v.x.StaffUserRoleId, r => r.Id,
                (v, r) => new { v.ProjectId, v.Date, v.x.Id, v.x.Fee.Amount, v.x.Fee.IsToman, v.x.NoPay, r.RoleId, Role = r.Role.Title, r.UserId })
            .Where(x => db.Set<ProjectStaff>().Any(s => s.Id == x.Id)).ToListAsync(ct);
        var equipment = await db.Set<ProjectEquipment>().AsNoTracking().Join(times.Where(x => x.EquipmentsActive), x => x.ProjectTimeId, t => t.Id,
            (x, t) => new { t.ProjectId, x.Equipment.Title, x.Cost.Amount, x.Cost.IsToman }).ToListAsync(ct);
        var expenses = await db.Set<Cost>().AsNoTracking().Where(x => x.ProjectId != null && ids.Contains(x.ProjectId.Value)).OrderBy(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new { ProjectId = x.ProjectId.Value, x.ExpenseType.Title, x.Date, x.Description, x.Price }).ToListAsync(ct);
        var albums = (await db.Set<ProjectAlbum>().AsNoTracking().Join(times.Where(x => x.AlbumActive), x => x.ProjectTimeId, t => t.Id, (x, t) => t.ProjectId).Distinct().ToListAsync(ct)).ToHashSet();
        var people = await PeopleAsync([.. team.Select(x => x.UserId).Distinct()], ct);

        var (teamOf, equipmentOf, expensesOf) = (team.ToLookup(x => x.ProjectId), equipment.ToLookup(x => x.ProjectId), expenses.ToLookup(x => x.ProjectId));
        return [.. projects.Select(x => new ProfitFacts
        {
            Id = x.Id, Customer = x.Customer, FamilyId = x.FamilyId, Code = x.Code, Type = types[x.Id].FirstOrDefault(), Day = invoices.GetValueOrDefault(x.Id)?.Day, Invoiced = invoices.GetValueOrDefault(x.Id)?.Sum ?? 0,
            Team = [.. teamOf[x.Id].OrderBy(t => t.Date, StringComparer.Ordinal).ThenBy(t => t.Id).Select(t => new ProfitTeamRow(ExecutionRules.Normalize(t.Date), t.RoleId, t.Role,
                people.GetValueOrDefault(t.UserId).Name, StaffPayText.Money(t.Amount, t.IsToman, isToman), t.NoPay))],
            Equipment = [.. equipmentOf[x.Id].Select(e => new ProfitEquipment(e.Title, StaffPayText.Money(e.Amount, e.IsToman, isToman)))],
            Expenses = [.. expensesOf[x.Id].Select(e => new ProfitExpense(e.Title ?? "هزینه", e.Date, e.Description, e.Price))],
            HasAlbum = albums.Contains(x.Id)
        })];
    }

    #endregion

    #region Appointments

    public async Task<AppointmentTotals> AppointmentsAsync(ReportScope scope, string today, CancellationToken ct)
    {
        var rows = await Appointments(scope).GroupBy(x => new { x.IsCanceled, Ahead = x.Date.CompareTo(today) > 0 })
            .Select(g => new { g.Key.IsCanceled, g.Key.Ahead, Count = g.Count(), Minutes = g.Sum(x => x.Duration) }).ToListAsync(ct);
        return new AppointmentTotals(rows.Where(x => !x.IsCanceled && !x.Ahead).Sum(x => x.Count), rows.Where(x => !x.IsCanceled && !x.Ahead).Sum(x => x.Minutes),
            rows.Where(x => !x.IsCanceled && x.Ahead).Sum(x => x.Count), rows.Where(x => x.IsCanceled).Sum(x => x.Count));
    }

    public Task<int> NewCustomersAsync(ReportScope scope, CancellationToken ct) => NewFamilies(scope).CountAsync(ct);

    public async Task<List<ReportHallDto>> HallsAsync(ReportScope scope, CancellationToken ct)
    {
        var booked = await Appointments(scope).Where(x => !x.IsCanceled).GroupBy(x => x.HallId)
            .Select(g => new { HallId = g.Key, Count = g.Count(), Minutes = g.Sum(x => x.Duration) }).ToListAsync(ct);
        var (from, to, at) = (DateOnly.FromDateTime(scope.Period.LocalFrom), DateOnly.FromDateTime(scope.Period.LocalToExclusive), scope.LocationId);
        var days = db.Set<StudioWorkDay>().AsNoTracking().Where(x => !x.IsOff && x.MiladiDate >= from && x.MiladiDate < to && (at == null || x.Hall.ParentId == at));
        var shifts = (await days.SelectMany(x => x.Shifts.Where(s => s.EndTime > s.StartTime).Select(s => new { x.HallId, s.StartTime, s.EndTime })).ToListAsync(ct))
            .GroupBy(x => x.HallId).ToDictionary(g => g.Key, g => (int)g.Sum(x => (x.EndTime - x.StartTime).TotalMinutes));
        var ids = booked.Where(x => x.HallId != null).Select(x => x.HallId.Value).Union(shifts.Keys).ToList();
        var titles = await db.Set<Item>().AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Title }).ToDictionaryAsync(x => x.Id, x => x.Title, ct);
        var halls = ids.Select(id =>
        {
            var mine = booked.FirstOrDefault(x => x.HallId == id);
            return new ReportHallDto(id.ToString(), titles.GetValueOrDefault(id) ?? "سالن حذف‌شده", mine?.Count ?? 0, mine?.Minutes ?? 0, shifts.GetValueOrDefault(id));
        }).OrderByDescending(x => x.Count).ThenBy(x => x.Title, StringComparer.Ordinal).ToList();
        if (booked.FirstOrDefault(x => x.HallId == null) is { } without)
            halls.Add(new ReportHallDto(None, "بدون سالن", without.Count, without.Minutes, 0));
        return halls;
    }

    public Task<List<ReportShareDto>> CancelCausesAsync(ReportScope scope, CancellationToken ct)
        => CountsAsync(Appointments(scope).Where(x => x.IsCanceled).GroupBy(x => new { x.CancelCauseId, x.CancelCause.Title })
            .Select(g => new Share { Id = g.Key.CancelCauseId, Title = g.Key.Title, Count = g.Count() }), ct);

    public Task<List<ReportShareDto>> BookingMethodsAsync(ReportScope scope, CancellationToken ct)
        => CountsAsync(Appointments(scope).Where(x => !x.IsCanceled).GroupBy(x => new { x.BookingMethodId, x.BookingMethod.Title })
            .Select(g => new Share { Id = g.Key.BookingMethodId, Title = g.Key.Title, Count = g.Count() }), ct);

    public Task<List<ReportShareDto>> DiscoveryAsync(ReportScope scope, CancellationToken ct)
        => CountsAsync(NewFamilies(scope).GroupBy(x => x.DiscoveryMethodId)
            .Select(g => new Share { Id = g.Key, Title = db.Set<Item>().Where(i => i.Id == g.Key).Select(i => i.Title).FirstOrDefault(), Count = g.Count() }), ct);

    #endregion

    #region Staff

    public async Task<List<TeamFact>> TeamAsync(ReportScope scope, CancellationToken ct)
    {
        var (from, to, at) = (scope.Period.From, scope.Period.To, scope.LocationId);
        // Whoever takes appointments is counted by the appointments, not by the row copied to the project.
        const byte reservation = (byte)Roles.Reservation;
        var rows = await db.Set<ProjectStaff>().AsNoTracking()
            .Where(x => x.ProjectTime.StaffsActive && x.ProjectTime.Date.CompareTo(from) >= 0 && x.ProjectTime.Date.CompareTo(to) <= 0 && (at == null || x.ProjectTime.LocationId == at))
            .Select(x => new { x.StaffUserRoleId, x.ProjectTimeId, x.ProjectTime.ProjectId, Customer = x.ProjectTime.Project.Family.Title, x.ProjectTime.Project.FamilyId, x.ProjectTime.Project.Code, x.ProjectTime.Date,
                x.ProjectTime.Project.IsFailed, FailedAt = x.ProjectTime.Project.LastStepChangeTime })
            .ToListAsync(ct);
        var roleIds = rows.Select(x => x.StaffUserRoleId).Distinct().ToList();
        var roles = await db.Set<UserRole>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == db.CurrentTenantId && roleIds.Contains(x.Id))
            .Select(x => new { x.Id, x.UserId, x.RoleId, x.Role.Title }).ToDictionaryAsync(x => x.Id, ct);
        return [.. rows
            // The project ended before that day: the session was never held.
            .Where(x => !x.IsFailed || x.FailedAt == null || string.CompareOrdinal(x.FailedAt.Value.ToShamsi(), x.Date) >= 0)
            .Where(x => roles.TryGetValue(x.StaffUserRoleId, out var role) && role.RoleId != reservation)
            .Select(x => new TeamFact(roles[x.StaffUserRoleId].UserId, x.ProjectTimeId, x.ProjectId, x.Customer, x.Code, x.Date, roles[x.StaffUserRoleId].Title, x.FamilyId))];
    }

    public async Task<List<BookingFact>> BookingsAsync(ReportScope scope, CancellationToken ct)
    {
        var (from, to, at) = (scope.Period.LocalFrom, scope.Period.LocalToExclusive, scope.LocationId);
        // Booked by the customer on the website, and nobody of the studio named for it: nobody's work.
        var rows = await db.Set<Schedule>().AsNoTracking().Where(x => !x.IsCanceled && x.CreationTime >= from && x.CreationTime < to && (at == null || x.LocationId == at))
            .Where(x => x.ReservationPersonnelId != null || !db.Set<BookingRequest>().Any(b => b.ScheduleId == x.Id))
            .Select(x => new { UserId = x.ReservationPersonnelId ?? x.SchedulerId ?? x.CreatedById, x.Id, Customer = x.Family.Title, x.FamilyId, x.ProjectId, x.Date, x.CreationTime }).ToListAsync(ct);
        return [.. rows.Select(x => new BookingFact(x.UserId, x.Id, x.Customer, x.ProjectId, x.Date, x.CreationTime.ToShamsi(), x.FamilyId))];
    }

    /// <summary>People who left are named too; the tenant is restated because the filter is off.</summary>
    public async Task<Dictionary<long, (string Name, List<string> Roles)>> PeopleAsync(IReadOnlyCollection<long> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0)
            return [];
        var names = await db.Set<User>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == db.CurrentTenantId && userIds.Contains(x.Id))
            .Select(x => new { x.Id, x.FirstName, x.LastName }).ToListAsync(ct);
        var roles = (await db.Set<UserRole>().AsNoTracking().Where(x => x.Active && userIds.Contains(x.UserId)).OrderBy(x => x.RoleId)
            .Select(x => new { x.UserId, x.Role.Title }).ToListAsync(ct)).ToLookup(x => x.UserId, x => x.Title);
        return names.ToDictionary(x => x.Id, x => ($"{x.FirstName} {x.LastName}".Trim(), roles[x.Id].Distinct().ToList()));
    }

    #endregion
}
