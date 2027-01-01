using System.Globalization;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Contracts;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.StaffDay;

/// <summary>Turns the facts of a day into what the manager reads: one card per person, newest first. Pure.</summary>
public static class StaffDayBuilder
{
    /// <summary>Rows written by one press of a button are this close to each other at most.</summary>
    private static readonly TimeSpan SamePress = TimeSpan.FromSeconds(5);

    private static readonly (StaffActKind[] Kinds, string Key, string Title)[] Chips =
    [
        ([StaffActKind.Edit], "edit", "ویرایش"),
        ([StaffActKind.Delete], "delete", "حذف"),
        ([StaffActKind.Cancel], "cancel", "لغو نوبت"),
        ([StaffActKind.Done], "done", "کار تمام‌شده"),
        ([StaffActKind.Appointment], "appointment", "نوبت"),
        ([StaffActKind.Followup, StaffActKind.FollowupClosed], "followup", "پیگیری"),
        ([StaffActKind.Invoice], "invoice", "فاکتور"),
        ([StaffActKind.Receipt], "receipt", "دریافت وجه"),
        ([StaffActKind.Refund], "refund", "عودت وجه"),
        ([StaffActKind.Cheque], "cheque", "چک"),
        ([StaffActKind.Cost], "cost", "هزینه"),
        ([StaffActKind.Customer], "customer", "مشتری جدید"),
        ([StaffActKind.Project], "project", "پروژه جدید"),
        ([StaffActKind.Step, StaffActKind.Status], "step", "تغییر مرحله"),
        ([StaffActKind.Return], "return", "برگشت کار"),
        ([StaffActKind.CorrectionDone], "correction", "اصلاحیه انجام‌شده"),
        ([StaffActKind.Photos], "photos", "عکس بارگذاری‌شده"),
        ([StaffActKind.Note], "note", "یادداشت پروژه"),
        ([StaffActKind.Session], "session", "نوبت در برنامهٔ روز")
    ];

    public static StaffDayDto Build(StaffDayFacts facts, StaffDayScope scope, DateTime nowTehran, string currency, int? roleId = null)
    {
        var acts = Tidy(facts.Acts).ToLookup(x => x.UserId);
        var cards = new List<(StaffPerson Person, List<StaffAct> Acts, bool Present, StaffDayPersonDto Card)>();
        var absent = new List<(DateTime? Last, StaffDayAbsentDto Row)>();
        foreach (var person in facts.People.Where(x => roleId is null || x.Roles.Any(r => r.Id == roleId)))
        {
            var own = acts[person.UserId].ToList();
            var presence = facts.Presence.GetValueOrDefault(person.UserId);
            var worked = own.Exists(x => x.Kind != StaffActKind.Session);
            var open = presence?.FirstUtc is null && presence?.OpenSinceUtc is not null && (presence.SeenThatDay || worked);
            var present = presence?.FirstUtc is not null || open || worked;
            var roles = person.Roles.Select(x => new StaffDayRoleDto(x.Id, x.Title)).ToList();

            if (own.Count > 0 || present)
                cards.Add((person, own, present, new StaffDayPersonDto(person.UserId, person.Name, roles,
                    Clock(presence?.FirstUtc), open ? Tehran(presence.OpenSinceUtc.Value).ToShamsi() : null,
                    worked ? Clock(own.Where(x => x.Kind != StaffActKind.Session).Max(x => x.AtUtc)) : null,
                    Counts(own), Order(own).Select(x => Item(x, currency)).ToList())));
            if (!present && person.CanSignIn)
                absent.Add((presence?.LastUtc, new StaffDayAbsentDto(person.UserId, person.Name, roles,
                    presence?.LastUtc is { } last ? $"{Tehran(last).ToShamsi()} {Clock(last)}" : null)));
        }

        var all = cards.SelectMany(x => x.Acts).ToList();
        int Of(params StaffActKind[] kinds) => all.Where(x => kinds.Contains(x.Kind)).Sum(x => x.Count);
        var today = nowTehran.Date == scope.Day.Date;
        return new StaffDayDto(scope.Date, InWords(scope), nowTehran.ToShamsi(), scope.Day.AddDays(-1).ToShamsi(), today ? null : scope.Day.AddDays(1).ToShamsi(),
            today ? nowTehran.ToString("HH:mm", CultureInfo.InvariantCulture) : null,
            facts.EditsSinceUtc is { } since ? Tehran(since).ToShamsi() : null,
            new StaffDayTotalsDto(cards.Count(x => x.Present && x.Person.CanSignIn), cards.Count(x => x.Present && x.Person.CanSignIn) + absent.Count,
                Of(StaffActKind.Edit, StaffActKind.Delete, StaffActKind.Cancel), DoneWorks(all), Of(StaffActKind.Appointment),
                Of(StaffActKind.Followup), Of(StaffActKind.Receipt)),
            facts.People.SelectMany(x => x.Roles).DistinctBy(x => x.Id).OrderBy(x => x.Id).Select(x => new StaffDayRoleDto(x.Id, x.Title)).ToList(),
            // The manager knows their own work; who recorded something comes before who was only on the programme.
            cards.OrderBy(x => x.Person.IsAdmin).ThenBy(x => x.Card.LastAt is null).ThenByDescending(x => x.Card.LastAt, StringComparer.Ordinal).ThenBy(x => x.Person.Name, StringComparer.Ordinal)
                .Select(x => x.Card).ToList(),
            absent.OrderByDescending(x => x.Last).ThenBy(x => x.Row.Name, StringComparer.Ordinal).Select(x => x.Row).ToList());
    }

    #region One press, one row

    private static IEnumerable<StaffAct> Tidy(IReadOnlyList<StaffAct> acts)
    {
        bool SamePressAs(StaffAct a, StaffAct b) => a.UserId == b.UserId && (a.AtUtc - b.AtUtc).Duration() <= SamePress;
        var created = acts.Where(x => x.Kind == StaffActKind.Project).ToLookup(x => x.ProjectId);
        var returns = acts.Where(x => x.Kind == StaffActKind.Return).ToLookup(x => (x.ProjectId, x.Board));
        var kept = new List<StaffAct>();
        foreach (var act in acts.OrderBy(x => x.AtUtc))
        {
            if (act.Kind is StaffActKind.Step or StaffActKind.Status or StaffActKind.Done && act.Board != null
                // The first status and steps of a new project, and the move a return already tells with its reason.
                && (created[act.ProjectId].Any(x => SamePressAs(x, act)) || returns[(act.ProjectId, act.Board)].Any(x => x.FromId == act.FromId && SamePressAs(x, act))))
                continue;
            if (act.Kind == StaffActKind.Edit)
            {
                // A command that saves twice has written two records of one edit.
                var before = kept.FindLastIndex(x => x.Kind == StaffActKind.Edit && x.Subject == act.Subject && x.SubjectId == act.SubjectId && SamePressAs(x, act));
                if (before >= 0)
                {
                    var changes = Merge(kept[before].Changes, act.Changes);
                    if (changes.Count == 0)
                        kept.RemoveAt(before);
                    else
                        kept[before] = act with { Changes = changes };
                    continue;
                }
            }
            kept.Add(act);
        }
        return kept;
    }

    private static List<StaffChange> Merge(IReadOnlyList<StaffChange> first, IReadOnlyList<StaffChange> second)
    {
        var merged = first.ToList();
        foreach (var change in second)
        {
            var at = merged.FindIndex(x => x.Label == change.Label && x.To == change.From && x.ToAmount == change.FromAmount);
            if (at < 0)
                merged.Add(change);
            else if (merged[at].From == change.To && merged[at].FromAmount == change.ToAmount)
                merged.RemoveAt(at);
            else
                merged[at] = merged[at] with { To = change.To, ToAmount = change.ToAmount };
        }
        return merged;
    }

    /// <summary>Work first, newest on top; then the programme of the day in its own order.</summary>
    private static IEnumerable<StaffAct> Order(List<StaffAct> acts)
        => acts.Where(x => x.Kind != StaffActKind.Session).OrderByDescending(x => x.AtUtc)
            .Concat(acts.Where(x => x.Kind == StaffActKind.Session).OrderBy(x => x.AtUtc));

    private static List<StaffDayCountDto> Counts(List<StaffAct> acts)
        => Chips.Select(c => new StaffDayCountDto(c.Key, c.Title,
                c.Key == "done" ? DoneWorks(acts) : acts.Where(x => c.Kinds.Contains(x.Kind)).Sum(x => x.Count)))
            .Where(x => x.Count > 0).ToList();

    /// <summary>The time marked as done and the card moved to the last step are the same finished work.</summary>
    private static int DoneWorks(IEnumerable<StaffAct> acts)
        => acts.Where(x => x.Kind == StaffActKind.Done).Select(x => (x.ProjectId, x.Board)).Distinct().Count();

    #endregion

    #region Sentences

    private static StaffDayItemDto Item(StaffAct x, string currency)
    {
        var (title, detail) = Words(x, currency);
        var deletion = x.Kind == StaffActKind.Delete;
        // What is deleted has no «after»: its last values are the detail.
        if (deletion && x.Changes.Count > 0)
            detail = Join(detail, string.Join("، ", x.Changes.Select(c => $"{c.Label}: {Value(c.From, c.FromAmount, currency)}")));
        return new StaffDayItemDto(Clock(x.AtUtc), x.Kind switch
            {
                StaffActKind.Edit => "edit", StaffActKind.Delete => "delete", StaffActKind.Cancel => "cancel",
                StaffActKind.Done or StaffActKind.CorrectionDone => "done", StaffActKind.Session => "plan", _ => "work"
            },
            Chips.First(c => c.Kinds.Contains(x.Kind)).Key, title, detail, x.Customer, x.FamilyId, x.ProjectId, x.ProjectCode, x.BySupport,
            deletion ? [] : x.Changes.Select(c => new StaffDayChangeDto(c.Label, Value(c.From, c.FromAmount, currency), Value(c.To, c.ToAmount, currency))).ToList());
    }

    private static (string Title, string Detail) Words(StaffAct x, string currency)
    {
        var amount = x.Amount is { } sum ? Money(sum, currency) : null;
        var work = x.Board switch
        {
            ProductionTransitionKind.PhotoStage => "کار عکس",
            ProductionTransitionKind.VideoStage => "کار فیلم",
            ProductionTransitionKind.AlbumStage => "کار آلبوم",
            _ => "پروژه"
        };
        var move = x.From is null ? x.To is null ? null : $"به «{x.To}»" : x.To is null ? $"از «{x.From}»" : $"از «{x.From}» به «{x.To}»";
        return x.Kind switch
        {
            StaffActKind.Edit => ($"{Thing(x)} را ویرایش کرد", x.Text),
            StaffActKind.Delete => ($"{Thing(x)} را حذف کرد", x.Text),
            StaffActKind.Cancel => ("نوبت را لغو کرد", Join(x.Name, x.Text)),
            StaffActKind.Done => ($"{work} را تمام کرد", Join(move, x.Text)),
            StaffActKind.Appointment => ("نوبت ثبت کرد", Join(x.Name, x.Text)),
            StaffActKind.Followup => ("پیگیری ثبت کرد", Join(x.Name, x.Text)),
            StaffActKind.FollowupClosed => ("پرونده پیگیری را بست", Join(x.Name, x.Text)),
            StaffActKind.Invoice => ($"فاکتور {x.Name} را ثبت کرد", amount),
            StaffActKind.Receipt => ($"{x.Name} ثبت کرد", Join(amount, x.Text)),
            StaffActKind.Refund => ("عودت وجه ثبت کرد", Join(amount, x.Text)),
            StaffActKind.Cost => ("هزینه ثبت کرد", Join(x.Name, amount, x.Text)),
            StaffActKind.Customer => ("مشتری جدید ثبت کرد", x.Text),
            StaffActKind.Project => ("پروژه جدید ساخت", x.Text),
            StaffActKind.Status => ("وضعیت پروژه را تغییر داد", move),
            StaffActKind.Step => (x.From is null ? $"{work} را شروع کرد" : x.To is null ? $"{work} را به پروژه‌های آزاد برگرداند"
                : x.Backward ? $"{work} را به مرحله قبل برد" : $"{work} را به مرحله بعد برد", move),
            StaffActKind.Return => ($"{work} را{(x.Name is null ? "" : $" برای {x.Name}")} برگرداند", Join(move, x.Text)),
            StaffActKind.CorrectionDone => ($"اصلاحیه {work} را انجام داد", x.Text),
            StaffActKind.Cheque => ($"{x.Name}", Join(amount, x.Text)),
            StaffActKind.Photos => ($"{x.Count} عکس برای مشتری بارگذاری کرد", x.Text),
            StaffActKind.Note => ("برای پروژه یادداشت گذاشت", x.Text),
            _ => ("نوبت داشت", Join(x.Name, x.Text))
        };
    }

    private static string Thing(StaffAct x)
    {
        var name = string.IsNullOrWhiteSpace(x.Name) ? "" : $" {x.Name}";
        return x.Subject switch
        {
            StaffEditSubject.Invoice => $"فاکتور{name}",
            StaffEditSubject.Payment => string.IsNullOrWhiteSpace(x.Name) ? "دریافت وجه" : x.Name,
            StaffEditSubject.Cost => $"هزینه{name}",
            StaffEditSubject.Appointment => $"نوبت{name}",
            StaffEditSubject.Project => $"پروژه{name}",
            StaffEditSubject.Customer => "اطلاعات مشتری",
            StaffEditSubject.Followup => $"پیگیری{name}",
            _ => x.Name
        };
    }

    private static string Value(string text, decimal? amount, string currency)
        => amount is { } sum ? Join(text, Money(sum, currency)) : text;

    private static string Money(decimal amount, string currency) => $"{amount.ToString("#,0.##", CultureInfo.InvariantCulture)} {currency}";

    private static string Join(params string[] parts)
        => parts.Where(x => !string.IsNullOrWhiteSpace(x)).ToList() is { Count: > 0 } words ? string.Join("، ", words) : null;

    private static string InWords(StaffDayScope scope)
    {
        var date = scope.Date.Split('/').Select(int.Parse).ToArray();
        return $"{ContractFormatter.WeekDays[(int)scope.Day.DayOfWeek]} {date[2]} {ContractFormatter.MonthNames[date[1] - 1]} {date[0]}";
    }

    private static DateTime Tehran(DateTime utc) => AlertTime.ToTehran(utc);

    private static string Clock(DateTime? utc) => utc is { } at ? Tehran(at).ToString("HH:mm", CultureInfo.InvariantCulture) : null;

    #endregion
}
