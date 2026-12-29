using Studio.Domain.Enums;

namespace Studio.Application.Features.StaffPay.Engine;

/// <summary>
/// Turns the recorded work into what each person earned, what is on its way and what cannot be calculated. Pure: the same
/// <see cref="PayWorld"/> always gives the same result. One work gives a person at most one line per role (a percentage: one
/// per invoice and month), and nothing is dropped silently: due work without a rate, quantity or person becomes an issue.
/// </summary>
public sealed class PayCalculator
{
    private const byte Reservation = (byte)Domain.Enums.Roles.Reservation;

    private readonly PayWorld _world;
    private readonly PayRules _rules;
    private readonly ILookup<long, PayInvoice> _projectInvoices;
    private readonly Dictionary<long, PayInvoice> _invoices;
    private readonly HashSet<(long ProjectId, PaySource Source, long UserId)> _named;
    private readonly List<Earned> _earned = [];
    private readonly List<PayLine> _lines = [];
    private readonly List<PayPending> _pending = [];
    private readonly List<PayIssue> _issues = [];

    /// <summary>A line whose tier is not decided yet: tiers need the whole month in order.</summary>
    private sealed record Earned(PayLine Line, bool CountsForTiers);

    private enum State { Done, Waiting, HalfDone, Never }
    private readonly record struct Progress(State State, string Day = null, PayPendingReason Reason = default, bool DayUnknown = false);

    private PayCalculator(PayWorld world)
    {
        _world = world;
        _rules = new PayRules(world.Rules);
        _projectInvoices = world.Invoices.Where(x => x.ProjectId != null).ToLookup(x => x.ProjectId.Value);
        _invoices = world.Invoices.ToDictionary(x => x.Id);
        _named = world.Works.Where(x => x.ProjectId != null && x.UserId != null).Select(x => (x.ProjectId.Value, x.Source, x.UserId.Value)).ToHashSet();
    }

    public static PayResult Calculate(PayWorld world)
    {
        if (string.IsNullOrEmpty(world.StartDate))
            return new PayResult([], [], []);
        var calculator = new PayCalculator(world);
        calculator.Run();
        return new PayResult(
            [.. calculator._lines.OrderBy(x => x.EarnedOn, StringComparer.Ordinal).ThenBy(x => x.Work.Source).ThenBy(x => x.Work.SourceId)],
            calculator._pending, calculator._issues);
    }

    private void Run()
    {
        var works = MergeReservations().Where(x => !Before(x.Day, _world.StartDate)).ToList();
        var percent = new List<(PayWork Work, PayRule Rule)>();
        foreach (var work in works)
        {
            if (work.UserId == null)
                Unassigned(work);
            else if (work.NoPay || work.Typed > 0)
                ByHand(work);
            else if (ByRule(work) is { } rule)
                percent.Add((work, rule));
        }
        Percentages(works, percent);
        ApplyTiers();
    }

    /// <summary>
    /// A booking can stand on the appointment and, copied, on the team of its project time. It is one work: the appointment's,
    /// with the amount typed on the team row. A team row without such an appointment counts by itself.
    /// </summary>
    private List<PayWork> MergeReservations()
    {
        var rows = _world.Works.Where(x => x.Source == PaySource.TeamRow && x.RoleId == Reservation && x.ScheduleId != null)
            .ToLookup(x => x.ScheduleId.Value);
        var merged = new HashSet<long>();
        var result = new List<PayWork>();
        foreach (var work in _world.Works.Where(x => x.Source == PaySource.Appointment))
        {
            var mine = rows[work.ScheduleId ?? work.SourceId].Where(x => work.UserId == null || x.UserId == work.UserId).ToList();
            var others = rows[work.ScheduleId ?? work.SourceId].Except(mine).ToList();
            if (work.UserId == null && mine.Count > 0)
                continue; // only the project's team names who took it
            foreach (var row in mine)
                merged.Add(row.SourceId);
            var row0 = mine.FirstOrDefault(x => x.NoPay || x.Typed > 0) ?? mine.FirstOrDefault();
            result.Add(row0 == null || work.NoPay || work.Typed > 0 ? work with { TeamRowId = row0?.SourceId }
                : work with { TeamRowId = row0.SourceId, Typed = row0.Typed, NoPay = row0.NoPay });
            foreach (var other in others.Where(x => !x.NoPay && x.Typed == 0))
            {
                merged.Add(other.SourceId);
                if (!Before(other.Day, _world.StartDate) && Before(other.Day, _world.Today) && Commission(other) != null)
                    _issues.Add(new PayIssue(other, PayIssueCode.OtherReserver));
            }
        }
        result.AddRange(_world.Works.Where(x => x.Source != PaySource.Appointment && !(x.Source == PaySource.TeamRow && merged.Contains(x.SourceId))));
        return result;
    }

    /// <summary>The rule that pays per work or by percentage, if any.</summary>
    private PayRule Commission(PayWork work)
        => _rules.Find(work.RoleId, work.Work, work.UserId, work.TypeIds, work.RateDay) is { } rule && rule.Method != StaffPayMethod.None ? rule : null;

    private void Unassigned(PayWork work)
    {
        var rule = Commission(work);
        if (rule != null && Reach(work, rule).State == State.Done)
            _issues.Add(new PayIssue(work, PayIssueCode.NoPerson));
    }

    private void ByHand(PayWork work)
    {
        var progress = Finish(work);
        // An amount an Admin set for unfinished work of a failed project is the answer to that question.
        if (progress.State == State.HalfDone)
            progress = new Progress(State.Done, Later(FailedOn(work), work.Day), DayUnknown: FailedOn(work) == null);
        if (progress.State == State.Never)
            return;
        if (progress.State == State.Waiting)
        {
            if (!work.NoPay)
                _pending.Add(new PayPending(work, work.UserId.Value, progress.Reason, work.Typed, null));
            return;
        }
        Add(new PayLine
        {
            Work = work, UserId = work.UserId.Value, Kind = work.NoPay ? PayLineKind.NoPay : PayLineKind.Typed,
            EarnedOn = progress.Day, DayUnknown = progress.DayUnknown, Unit = StaffPayUnit.Job, Quantity = 1,
            Amount = work.NoPay ? 0 : work.Typed
        });
    }

    /// <returns>The rule when it is a percentage; those need the whole project.</returns>
    private PayRule ByRule(PayWork work)
    {
        var rule = _rules.Find(work.RoleId, work.Work, work.UserId, work.TypeIds, work.RateDay);
        if (rule == null)
        {
            var done = Finish(work);
            if (done.State is State.Done or State.HalfDone && !Before(done.Day ?? work.Day, _world.StartDate))
                _issues.Add(new PayIssue(work, PayIssueCode.NoRule));
            return null;
        }
        if (rule.Method == StaffPayMethod.None)
            return null;
        if (rule.Method == StaffPayMethod.Percent)
            return rule;

        var progress = Reach(work, rule);
        var clip = work.ClipTypeId != null && rule.ClipAmounts.TryGetValue(work.ClipTypeId.Value, out var amount) ? amount : (decimal?)null;
        var quantity = clip != null ? 1 : Quantity(work, rule.Unit);
        switch (progress.State)
        {
            case State.Waiting:
                _pending.Add(new PayPending(work, work.UserId.Value, progress.Reason,
                    quantity == null ? null : WholeMoney(clip ?? quantity.Value * rule.Rate), rule));
                break;
            case State.HalfDone:
                _issues.Add(new PayIssue(work, PayIssueCode.FailedHalfDone));
                break;
            case State.Done when Before(progress.Day, _world.StartDate):
                break;
            case State.Done when quantity == null:
                _issues.Add(new PayIssue(work, rule.Unit switch
                {
                    StaffPayUnit.Sheet => PayIssueCode.NoSheetCount,
                    StaffPayUnit.Minute => PayIssueCode.NoFilmLength,
                    _ => PayIssueCode.NoPhotoCount
                }));
                break;
            case State.Done:
                var line = new PayLine
                {
                    Work = work, UserId = work.UserId.Value, EarnedOn = progress.Day, DayUnknown = progress.DayUnknown, Rule = rule,
                    Kind = clip != null ? PayLineKind.Clip : PayLineKind.Unit, Unit = clip != null ? StaffPayUnit.Job : rule.Unit,
                    Quantity = quantity.Value, Amount = clip ?? 0
                };
                if (clip != null)
                    Add(line);
                else
                    _earned.Add(new Earned(line, rule.ProjectTypeId == null));
                break;
        }
        return null;
    }

    private static decimal? Quantity(PayWork work, StaffPayUnit unit) => unit switch
    {
        StaffPayUnit.SelectedPhoto => work.Photos,
        StaffPayUnit.Sheet => work.Sheets,
        StaffPayUnit.Minute => work.Minutes is > 0 ? work.Minutes : null,
        _ => 1
    };

    #region Percentages

    private void Percentages(List<PayWork> works, List<(PayWork Work, PayRule Rule)> percent)
    {
        // One pool per project (or per appointment that has no project), role and kind of work.
        static (byte, StaffPayWork, long, long) Pool(PayWork x) => (x.RoleId, x.Work, x.ProjectId ?? 0, x.ProjectId == null ? x.SourceId : 0);

        var people = works.Where(x => x.UserId != null && !Dropped(x)).ToLookup(Pool, x => x.UserId.Value);
        foreach (var pool in percent.Where(x => !Dropped(x.Work)).GroupBy(x => Pool(x.Work)))
        {
            var sharedBy = people[pool.Key].Distinct().Count();
            var invoices = pool.SelectMany(x => InvoicesOf(x.Work)).DistinctBy(x => x.Id).ToList();
            foreach (var mine in pool.GroupBy(x => x.Work.UserId.Value))
            {
                // Several times of one project are one sale: the earliest one's rule decides.
                var (work, rule) = mine.OrderBy(x => x.Work.RateDay, StringComparer.Ordinal).ThenBy(x => x.Work.SourceId).First();
                if (invoices.Count == 0)
                {
                    if (!Failed(work))
                        _pending.Add(new PayPending(work, mine.Key, PayPendingReason.NoInvoice, null, rule));
                    continue;
                }
                foreach (var invoice in invoices)
                    Share(work, rule, invoice, sharedBy);
            }
        }
    }

    private void Share(PayWork work, PayRule rule, PayInvoice invoice, int sharedBy)
    {
        if (invoice.Final <= 0)
            return;
        var whole = Math.Max(0, PercentBase(rule, invoice)) / sharedBy;
        decimal paid = 0;
        var pieces = new List<(string Day, decimal Amount)>();
        foreach (var receipt in invoice.Receipts.OrderBy(x => x.Day, StringComparer.Ordinal))
        {
            var amount = Math.Min(receipt.Amount, invoice.Final - paid);
            if (amount <= 0)
                continue;
            paid += amount;
            pieces.Add((Later(receipt.Day, invoice.Day), amount));
        }
        foreach (var month in pieces.Where(x => !Before(x.Day, _world.StartDate)).GroupBy(x => x.Day[..7]))
        {
            var received = month.Sum(x => x.Amount);
            _earned.Add(new Earned(new PayLine
            {
                Work = work, UserId = work.UserId.Value, Kind = PayLineKind.Percent, Rule = rule, Invoice = invoice, SharedBy = sharedBy,
                Received = received, EarnedOn = month.Max(x => x.Day), Quantity = whole * received / invoice.Final
            }, rule.ProjectTypeId == null));
        }
        var rest = whole * (invoice.Final - paid) / invoice.Final;
        if (rest > 0 && !Failed(work))
            _pending.Add(new PayPending(work, work.UserId.Value, PayPendingReason.CustomerOwes, WholeMoney(rest * rule.Rate / 100), rule));
    }

    private static decimal PercentBase(PayRule rule, PayInvoice x) => rule.PercentBase switch
    {
        StaffPayPercentBase.BeforeDiscount => x.Sum,
        StaffPayPercentBase.AfterDiscountWithTax => x.Sum - x.Discount + x.Tax,
        StaffPayPercentBase.BeforeDiscountWithTax => x.Sum + x.Tax,
        _ => x.Sum - x.Discount
    };

    private IEnumerable<PayInvoice> InvoicesOf(PayWork work)
        => (work.ProjectId == null ? [] : _projectInvoices[work.ProjectId.Value])
            .Concat(work.InvoiceId != null && _invoices.TryGetValue(work.InvoiceId.Value, out var own) ? [own] : []);

    /// <summary>The project ended before this session: the work was never done, though its share of money kept stays.</summary>
    private bool Dropped(PayWork work)
        => Failed(work) && work.Source is not (PaySource.TeamRow or PaySource.Appointment) && Finish(work).State == State.Never;

    #endregion

    /// <summary>Works in the order they were earned; each month starts at zero for each person and kind of work.</summary>
    private void ApplyTiers()
    {
        foreach (var group in _earned.GroupBy(x => (x.Line.UserId, x.Line.Work.RoleId, x.Line.Work.Work, Month: x.Line.EarnedOn[..7])))
        {
            // Photos and money do not add up, should the method change within a month.
            var counted = new Dictionary<(StaffPayMethod, StaffPayUnit), decimal>();
            foreach (var (line, counts) in group.OrderBy(x => x.Line.EarnedOn, StringComparer.Ordinal)
                         .ThenBy(x => x.Line.Work.Source).ThenBy(x => x.Line.Work.SourceId).ThenBy(x => x.Line.Invoice?.Id))
            {
                var key = (line.Rule.Method, line.Rule.Unit);
                var before = counts ? counted.GetValueOrDefault(key) : 0;
                var segments = PayRules.Split(line.Rule, before, line.Quantity);
                if (counts)
                    counted[key] = before + line.Quantity;
                // Rounded down once per line, to a whole unit of money.
                _lines.Add(line with { Segments = segments, Amount = WholeMoney(segments.Sum(x => x.Amount)) });
            }
        }
    }

    private void Add(PayLine line)
    {
        if (!Before(line.EarnedOn, _world.StartDate))
            _lines.Add(line);
    }

    #region When

    /// <summary>The work itself, and then the extra condition of the rule.</summary>
    private Progress Reach(PayWork work, PayRule rule)
    {
        if (rule.EarnWhen == StaffPayEarnWhen.DepositPaid && work.Source == PaySource.Appointment)
            return !work.DepositRequired ? new Progress(State.Done, work.RegisteredOn)
                : work.DepositOn != null ? new Progress(State.Done, work.DepositOn)
                : new Progress(State.Waiting, Reason: PayPendingReason.DepositNotPaid);

        var done = Finish(work);
        if (done.State != State.Done || work.ProjectId == null || rule.Method == StaffPayMethod.Percent || Failed(work))
            return done; // finished work of a failed project stays paid
        switch (rule.EarnWhen)
        {
            case StaffPayEarnWhen.ProjectStatus when rule.ProjectStatusId != null:
                var project = _world.Projects[work.ProjectId.Value];
                if (!Reached(project, PayMoveKind.Status, project.StatusId, rule.ProjectStatusId.Value, _world.StatusPriority, out var on))
                    return new Progress(State.Waiting, Reason: PayPendingReason.StatusNotReached);
                return done with { Day = Later(done.Day, on), DayUnknown = done.DayUnknown || on == null };
            case StaffPayEarnWhen.InvoicePaid:
                var invoices = InvoicesOf(work).DistinctBy(x => x.Id).ToList();
                if (invoices.Count == 0 || invoices.Any(x => x.Receipts.Sum(r => r.Amount) < x.Final))
                    return new Progress(State.Waiting, Reason: PayPendingReason.InvoiceNotPaid);
                var last = invoices.SelectMany(x => x.Receipts).Select(x => x.Day).Append(done.Day).Max(StringComparer.Ordinal);
                return done with { Day = last };
            default:
                return done;
        }
    }

    /// <summary>Whether the work was carried out.</summary>
    private Progress Finish(PayWork work)
    {
        var project = work.ProjectId == null ? null : _world.Projects.GetValueOrDefault(work.ProjectId.Value);
        var failedOn = FailedOn(work);
        var failedBefore = failedOn != null && Before(failedOn, work.Day);
        if (work.Source is PaySource.TeamRow or PaySource.Appointment)
        {
            if (failedBefore)
                return new Progress(State.Never);
            return Before(work.Day, _world.Today) ? new Progress(State.Done, work.Day)
                : Failed(work) ? new Progress(State.Never)
                : new Progress(State.Waiting, Reason: PayPendingReason.DayNotReached);
        }
        if (project == null)
            return new Progress(State.Never);
        if (work.DoneOn != null)
            return new Progress(State.Done, Later(work.Day, work.DoneOn));

        var (kind, current, target) = work.Source switch
        {
            PaySource.Photo => (PayMoveKind.Photo, project.PhotoStepId, _world.PhotoDoneStepId),
            PaySource.Album => (PayMoveKind.Album, project.AlbumStepId, _world.AlbumDoneStepId),
            _ => (PayMoveKind.Video, project.VideoStepId, _world.VideoDoneStepId)
        };
        if (target != null && current != null && Reached(project, kind, current.Value, target.Value, _world.StepPriority, out var on, x => SpeaksFor(x, work)))
            return new Progress(State.Done, Later(work.Day, on), DayUnknown: on == null);
        // A studio that does not move the steps still finishes its projects.
        if (project.Finished)
        {
            var finishedOn = project.Moves.LastOrDefault(x => x.Kind == PayMoveKind.Status && x.ToId == project.StatusId)?.Day;
            return new Progress(State.Done, Later(work.Day, finishedOn), DayUnknown: finishedOn == null);
        }
        if (project.Failed)
            return new Progress(failedBefore ? State.Never : State.HalfDone, failedOn);
        return new Progress(State.Waiting, Reason: PayPendingReason.StepNotReached);
    }

    /// <summary>
    /// A designer who takes the project to its last step finishes their own times, not those of a colleague on the same
    /// project: the colleague's wait for their own mark, their own move or the office's.
    /// </summary>
    private bool SpeaksFor(PayMove move, PayWork work)
        => move.ById == null || work.UserId == null || move.ById == work.UserId || !_named.Contains((work.ProjectId.Value, work.Source, move.ById.Value));

    /// <summary>
    /// Whether the project stands at <paramref name="target"/> or further, and since when: the entry after which it never went
    /// back before the target. A null day = reached, but not recorded when. With <paramref name="counts"/>, only the moves it
    /// accepts tell; when none of the recorded ones does, the target is not reached.
    /// </summary>
    private static bool Reached(PayProject project, PayMoveKind kind, long current, long target, IReadOnlyDictionary<long, int> priority, out string day,
        Func<PayMove, bool> counts = null)
    {
        day = null;
        if (!priority.TryGetValue(target, out var needed) || !priority.TryGetValue(current, out var now))
            return current == target;
        if (now < needed)
            return false;
        var recorded = false;
        foreach (var move in project.Moves.Where(x => x.Kind == kind).Reverse())
        {
            if (move.ToId == null || !priority.TryGetValue(move.ToId.Value, out var at) || at < needed)
                break;
            recorded = true;
            if (counts == null || counts(move))
                day = move.Day;
        }
        return !recorded || day != null;
    }

    private bool Failed(PayWork work)
        => work.ProjectId != null && _world.Projects.TryGetValue(work.ProjectId.Value, out var project) && project.Failed;

    private string FailedOn(PayWork work)
        => Failed(work) ? _world.Projects[work.ProjectId.Value] is var p ? p.Moves.LastOrDefault(x => x.Kind == PayMoveKind.Status && x.ToId == p.StatusId)?.Day : null : null;

    /// <summary>Rounds down; a third of a third that adds up to a whole amount is not one unit short.</summary>
    private static decimal WholeMoney(decimal amount) => Math.Floor(Math.Round(amount, 6));

    private static bool Before(string a, string b) => string.CompareOrdinal(a, b) < 0;
    private static string Later(string a, string b) => a == null ? b : b == null || Before(b, a) ? a : b;

    #endregion
}
