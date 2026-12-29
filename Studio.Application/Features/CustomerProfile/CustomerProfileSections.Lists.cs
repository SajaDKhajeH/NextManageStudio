using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Finance.Ledger;
using Studio.Application.Features.Loyalty;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerProfile;

using ProjectStatuses = Studio.Domain.Enums.ProjectStatuses;

public partial class GetCustomerProfileSectionQueryHandler
{
    private sealed record Section(List<ProfileRow> Rows, Dictionary<string, string> Labels = null, List<ProfileField> Summary = null);

    private static DateTime Local(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), AlertTime.Tehran);

    private static DateTime Today => Local(DateTime.UtcNow).Date;
    private static string Shamsi(DateTime local) => local.ToShamsi();
    private static string Join(string separator, params string[] parts) => string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    private static string Time(TimeSpan? time) => time?.ToString(@"hh\:mm");
    private static string Money(decimal amount) => CustomerBalanceRules.Whole(amount).ToString("N0");

    private static ProfileRow Row(string date, string title) => new() { Date = date, DateKey = date, Title = title };

    private static List<ProfileField> Fields(params (string Label, string Value)[] items)
        => items.Where(i => !string.IsNullOrWhiteSpace(i.Value)).Select(i => new ProfileField(i.Label, i.Value)).ToList();

    private async Task<string> CurrencyAsync(CancellationToken ct)
        => CustomerBalanceRules.CurrencyLabel(await CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct));

    // ── Appointments ───────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<Section> AppointmentsAsync(CancellationToken ct)
    {
        var id = _family.Id;
        var items = await uow.Schedules.AsNoTracking().Where(s => s.FamilyId == id)
            .Select(s => new
            {
                s.Id, s.Date, s.Time, s.Duration, s.ProjectId, ProjectCode = s.Project.Code, Topic = s.PhotoTopic.Title,
                Location = s.Location.Title, Hall = s.Hall.Title, Method = s.BookingMethod.Title,
                SchedulerFirst = s.Scheduler.FirstName, SchedulerLast = s.Scheduler.LastName,
                s.Description, s.IsCanceled, CancelCause = s.CancelCause.Title, s.CancelDesc
            })
            .ToListAsync(ct);

        var deposits = (await uow.Transactions.AsNoTracking()
                .Where(t => t.FamilyId == id && t.ScheduleId != null && t.PayRegard == PayRegards.ScheduleDeposit
                            && !t.IsVoided && t.VoidOfTransactionId == null)
                .GroupBy(t => t.ScheduleId.Value)
                .Select(g => new { ScheduleId = g.Key, Amount = g.Sum(t => t.BesPrice) })
                .ToListAsync(ct))
            .ToDictionary(x => x.ScheduleId, x => x.Amount);
        var currency = await CurrencyAsync(ct);

        var today = Shamsi(Today);
        var rows = items.Select(s =>
        {
            var key = s.IsCanceled ? "canceled" : string.CompareOrdinal(s.Date, today) >= 0 ? "upcoming" : "past";
            var row = Row(s.Date, s.Topic);
            row.Date = Join(" ", s.Date, Time(s.Time));
            row.Type = s.Topic;
            row.FilterType = key;
            row.Status = key == "canceled" ? "لغو شده" : key == "upcoming" ? "پیش رو" : "تاریخ گذشته";
            row.StatusTone = key == "canceled" ? "red" : key == "upcoming" ? "green" : "neutral";
            row.Location = Join(" / ", s.Location, s.Hall);
            row.Staff = Join(" ", s.SchedulerFirst, s.SchedulerLast);
            row.Amount = deposits.TryGetValue(s.Id, out var paid) ? $"{Money(paid)} {currency}" : null;
            row.Project = s.ProjectCode;
            row.Details = Fields(("مدت (دقیقه)", s.Duration > 0 ? s.Duration.ToString() : null), ("طریقه نوبت‌گیری", s.Method),
                ("پروژه", s.ProjectCode), ("توضیحات", s.Description), ("علت لغو", s.CancelCause), ("توضیح لغو", s.CancelDesc));
            return (Key: key, Sort: (s.Date, s.Time ?? TimeSpan.Zero, s.Id), Row: row.OpenProject(s.ProjectId));
        }).ToList();

        // Upcoming first (nearest on top), then the history newest first.
        var ordered = rows.Where(r => r.Key == "upcoming").OrderBy(r => r.Sort)
            .Concat(rows.Where(r => r.Key != "upcoming").OrderByDescending(r => r.Sort))
            .Select(r => r.Row).ToList();
        return new Section(ordered, new() { ["upcoming"] = "پیش رو", ["past"] = "گذشته", ["canceled"] = "لغو شده" });
    }

    // ── Projects, production, documents ────────────────────────────────────────────────────────────────────────────

    private sealed record ProjectInfo(long Id, string Code, string Title, DateTime CreationTime, long StatusId, string Status,
        ProjectStatuses StepKey, bool IsFailed, string Description, bool HasContract, string ContractNumber, string ContractDate,
        List<string> Types, string DesignerStep, string EditorStep, string AlbumStep);

    private sealed record TimeInfo(long Id, long ProjectId, string Date, TimeSpan? Time, string Location, string Hall,
        bool PhotosActive, bool VideosActive, bool AlbumActive, List<string> Staff);

    private sealed record WorkItem(long Id, long ProjectTimeId, string Staff, string Due);

    private Task<List<ProjectInfo>> ProjectInfosAsync(CancellationToken ct)
        => uow.Projects.AsNoTracking().Where(p => p.FamilyId == _family.Id)
            .OrderByDescending(p => p.CreationTime).ThenByDescending(p => p.Id)
            .Select(p => new ProjectInfo(p.Id, p.Code, p.Title, p.CreationTime, p.StatusId, p.Status.Title, p.Status.StepKey,
                p.IsFailed, p.Description, p.HasContract, p.ContractNumber, p.ContractDate,
                p.ProjectProjectTypes.Select(t => t.ProjectType.Title).ToList(),
                p.DesignerStep.Title, p.EditorStep.Title, p.AlbumDesignerStep.Title))
            .ToListAsync(ct);

    private Task<List<TimeInfo>> TimeInfosAsync(CancellationToken ct)
        => uow.ProjectTimes.AsNoTracking().Where(t => t.Project.FamilyId == _family.Id)
            .OrderBy(t => t.Date).ThenBy(t => t.Time).ThenBy(t => t.Id)
            .Select(t => new TimeInfo(t.Id, t.ProjectId, t.Date, t.Time, t.Location.Title, t.Hall.Title,
                t.PhotosActive, t.VideosActive, t.AlbumActive,
                t.Staffs.Select(s => s.StaffUserRole.User.FirstName + " " + s.StaffUserRole.User.LastName).ToList()))
            .ToListAsync(ct);

    private async Task<(List<WorkItem> Photos, List<WorkItem> Videos, List<WorkItem> Albums)> WorkItemsAsync(CancellationToken ct)
    {
        var id = _family.Id;
        var photos = await uow.ProjectPhotos.AsNoTracking().Where(x => x.ProjectTime.Project.FamilyId == id)
            .Select(x => new WorkItem(x.Id, x.ProjectTimeId, x.Designer.FirstName + " " + x.Designer.LastName, x.DeliveryDate))
            .ToListAsync(ct);
        var videos = await uow.ProjectVideos.AsNoTracking().Where(x => x.ProjectTime.Project.FamilyId == id)
            .Select(x => new WorkItem(x.Id, x.ProjectTimeId, x.Editor.FirstName + " " + x.Editor.LastName, x.DeliveryDate))
            .ToListAsync(ct);
        var albums = await uow.ProjectAlbums.AsNoTracking().Where(x => x.ProjectTime.Project.FamilyId == id)
            .Select(x => new WorkItem(x.Id, x.ProjectTimeId, x.Designer.FirstName + " " + x.Designer.LastName, x.DeliveryDate))
            .ToListAsync(ct);
        return (photos, videos, albums);
    }

    private static string ProjectTone(ProjectInfo p)
        => p.IsFailed || p.StepKey == ProjectStatuses.FailedFinished ? "red"
            : p.StepKey == ProjectStatuses.SuccessFinished ? "green" : "amber";

    private async Task<Section> ProjectsAsync(CancellationToken ct)
    {
        var projects = await ProjectInfosAsync(ct);
        var times = (await TimeInfosAsync(ct)).ToLookup(t => t.ProjectId);
        var work = await WorkItemsAsync(ct);
        var due = work.Photos.Concat(work.Videos).Concat(work.Albums).ToLookup(w => w.ProjectTimeId, w => w.Due);

        var rows = projects.Select(p =>
        {
            var sessions = times[p.Id].ToList();
            var row = Row(Shamsi(p.CreationTime), Join(" - ", p.Code, p.Title));
            row.Type = Join("، ", p.Types.ToArray());
            row.FilterType = p.StatusId.ToString();
            row.Status = p.Status;
            row.StatusTone = ProjectTone(p);
            row.Sessions = sessions.Count == 0 ? null : Join(" | ", sessions.Select(t => Join(" ", t.Date, Time(t.Time))).ToArray());
            row.Due = sessions.SelectMany(t => due[t.Id]).Where(d => !string.IsNullOrWhiteSpace(d)).Max(StringComparer.Ordinal);
            row.Details = Fields(("کد پروژه", p.Code), ("توضیحات", p.Description),
                ("شماره قرارداد", p.HasContract ? p.ContractNumber : null));
            row.Details.AddRange(sessions.SelectMany((t, i) => Fields(
                ($"تایم {i + 1}", Join(" - ", Join(" ", t.Date, Time(t.Time)), t.Location, t.Hall)),
                ($"تیم تایم {i + 1}", Join("، ", t.Staff.Distinct().ToArray())))));
            return row.OpenProject(p.Id);
        }).ToList();

        var labels = projects.GroupBy(p => p.StatusId.ToString()).ToDictionary(g => g.Key, g => g.First().Status);
        return new Section(rows, labels);
    }

    private async Task<Section> ProductionAsync(CancellationToken ct)
    {
        var projects = (await ProjectInfosAsync(ct)).ToDictionary(p => p.Id);
        var times = await TimeInfosAsync(ct);
        var work = await WorkItemsAsync(ct);
        var entries = await reader.GetStageEntriesAsync(projects.Keys.ToList(), ct);
        var rows = new List<ProfileRow>();

        void Add(List<WorkItem> items, TimeInfo time, bool active, string key, string label,
            ProductionTransitionKind kind, Func<ProjectInfo, string> stage)
        {
            if (!active || !projects.TryGetValue(time.ProjectId, out var p))
                return;
            foreach (var item in items.Where(i => i.ProjectTimeId == time.Id).OrderBy(i => i.Id))
            {
                var row = Row(time.Date, Join(" - ", p.Code, Join(" ", time.Date, Time(time.Time))));
                row.Type = label;
                row.FilterType = key;
                row.Stage = stage(p);
                // Only a recorded transition counts; older work has none and is never dated from something else.
                row.Entered = entries.TryGetValue((p.Id, kind), out var at) ? Local(at).ToShamsiWithTime() : "نامشخص";
                row.Staff = item.Staff?.Trim();
                row.Due = item.Due;
                row.Status = p.Status;
                row.StatusTone = ProjectTone(p);
                row.Project = p.Code;
                rows.Add(row.OpenProject(p.Id));
            }
        }

        foreach (var time in times.OrderByDescending(t => t.Date, StringComparer.Ordinal).ThenByDescending(t => t.Id))
        {
            Add(work.Photos, time, time.PhotosActive, "photo", "عکس", ProductionTransitionKind.PhotoStage, p => p.DesignerStep);
            Add(work.Videos, time, time.VideosActive, "video", "فیلم", ProductionTransitionKind.VideoStage, p => p.EditorStep);
            Add(work.Albums, time, time.AlbumActive, "album", "آلبوم", ProductionTransitionKind.AlbumStage, p => p.AlbumStep);
        }

        return new Section(rows, new() { ["photo"] = "عکس", ["video"] = "فیلم", ["album"] = "آلبوم" });
    }

    /// <summary>Contracts recorded on projects. The file itself stays behind the project page: no storage path is sent.</summary>
    private async Task<Section> DocumentsAsync(CancellationToken ct)
    {
        var rows = (await ProjectInfosAsync(ct)).Where(p => p.HasContract)
            .Select(p =>
            {
                var date = string.IsNullOrWhiteSpace(p.ContractDate) ? Shamsi(p.CreationTime) : p.ContractDate;
                var row = Row(date, Join(" ", "قرارداد", p.ContractNumber));
                row.Type = "قرارداد";
                row.FilterType = "contract";
                row.Project = p.Code;
                row.Status = p.Status;
                row.StatusTone = ProjectTone(p);
                return row.OpenProject(p.Id);
            })
            .OrderByDescending(r => r.DateKey, StringComparer.Ordinal).ToList();
        return new Section(rows, new() { ["contract"] = "قرارداد" });
    }

    // ── Finance ────────────────────────────────────────────────────────────────────────────────────────────────────

    private static readonly Dictionary<PayRegards, (string Key, string Label)> LedgerTypes = new()
    {
        [PayRegards.InvoicePrice] = ("invoice", "فاکتور"),
        [PayRegards.InvoiceDiscount] = ("discount", "تخفیف"),
        [PayRegards.CustomerPay] = ("receipt", "دریافت"),
        [PayRegards.ScheduleDeposit] = ("deposit", "بیعانه"),
        [PayRegards.CreditRefund] = ("refund", "بازپرداخت")
    };

    private async Task<Section> FinanceAsync(CancellationToken ct)
    {
        var ledger = await FamilyLedgerReader.LoadAsync(uow, _family.Id, ct);
        var currency = await CurrencyAsync(ct);

        var rows = ledger.Rows.Where(r => r.VoidOfId == null) // counter-entries only cancel a voided row, shown as such
            .OrderByDescending(r => r.Date, StringComparer.Ordinal).ThenByDescending(r => r.Id)
            .Select(r =>
            {
                var type = LedgerTypes.TryGetValue(r.PayRegard, out var t) ? t : ("other", "سایر");
                var invoice = r.InvoiceId is { } iid ? ledger.Invoice(iid) : null;
                var project = r.ProjectId ?? invoice?.ProjectId;
                var row = Row(r.Date, Join(" - ", invoice == null ? null : $"فاکتور {invoice.Code}", r.Description));
                row.Type = type.Item2;
                row.FilterType = type.Item1;
                row.Amount = $"{Money(Math.Abs(r.Bed - r.Bes))} {currency}";
                row.Balance = r.PayRegard == PayRegards.InvoicePrice && invoice != null && !r.IsVoided
                    ? $"{Money(invoice.Balance)} {currency}" : null;
                row.Status = r.IsVoided ? "باطل شده" : "ثبت شده";
                row.StatusTone = r.IsVoided ? "red" : "green";
                row.Details = Fields(("نحوه پرداخت", r.PayType), ("توضیحات", r.Description), ("علت ابطال", r.VoidReason),
                    ("پروژه", project is { } pid ? ledger.ProjectInfo(pid)?.Code : null));
                return row.OpenProject(project);
            }).ToList();

        var net = ledger.Net;
        var summary = Fields(("خرید خالص", $"{Money(ledger.TotalPayable)} {currency}"),
            (net > 0 ? "مانده بدهی" : net < 0 ? "بستانکاری" : "مانده حساب", $"{Money(Math.Abs(net))} {currency}"),
            ("اعتبار آزاد", $"{Money(ledger.UsableFreeCredit)} {currency}"));
        return new Section(rows, LedgerTypes.Values.ToDictionary(v => v.Key, v => v.Label), summary);
    }

    // ── Follow-ups ─────────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<Section> FollowupsAsync(CancellationToken ct)
    {
        var id = _family.Id;
        var cases = await uow.Tracks.AsNoTracking().Where(t => t.FamilyId == id)
            .Select(t => new { t.Id, t.TypeId, Type = t.Type.Title, t.IsCaseClosed, t.CloseSuccess, CloseReason = t.CloseReason.Title, t.CreationTime })
            .ToListAsync(ct);
        var details = (await uow.TrackDetails.AsNoTracking().Where(d => d.Track.FamilyId == id)
                .Select(d => new { d.Id, d.TrackId, d.Desc, d.Date, d.Time, d.NextDate, d.NextTime,
                    NextFirst = d.NextTrackBy.FirstName, NextLast = d.NextTrackBy.LastName })
                .ToListAsync(ct))
            .OrderByDescending(d => d.Date, StringComparer.Ordinal).ThenByDescending(d => d.Id)
            .ToLookup(d => d.TrackId);

        var rows = cases.Select(c =>
        {
            var last = details[c.Id].FirstOrDefault();
            var row = Row(string.IsNullOrEmpty(last?.Date) ? Shamsi(c.CreationTime) : last.Date, c.Type);
            row.Type = c.Type;
            row.FilterType = c.TypeId.ToString();
            row.Status = !c.IsCaseClosed ? "باز" : c.CloseSuccess ? "بسته - موفق" : "بسته - ناموفق";
            row.StatusTone = !c.IsCaseClosed ? "amber" : c.CloseSuccess ? "green" : "red";
            row.Staff = last == null ? null : Join(" ", last.NextFirst, last.NextLast);
            row.Due = c.IsCaseClosed || last == null ? null : Join(" ", last.NextDate, last.NextTime);
            row.Details = Fields(("علت بستن", c.CloseReason));
            row.Details.AddRange(details[c.Id].Take(50).SelectMany(d => Fields((Join(" ", d.Date, d.Time), d.Desc))));
            return row;
        }).OrderByDescending(r => r.DateKey, StringComparer.Ordinal).ToList();

        var labels = cases.GroupBy(c => c.TypeId.ToString()).ToDictionary(g => g.Key, g => g.First().Type);
        return new Section(rows, labels);
    }

    // ── SMS ────────────────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<Section> SmsAsync(CancellationToken ct)
    {
        var labels = new Dictionary<string, string>
        {
            ["sent"] = "ارسال شده", ["pending"] = "در صف", ["failed"] = "ناموفق", ["canceled"] = "لغو شده"
        };
        // Only messages addressed to the family's own parents; verification codes are never listed.
        var parents = new[] { _family.FatherId, _family.MotherId }.Where(x => x != null).Select(x => x.Value).ToList();
        if (parents.Count == 0)
            return new Section([], labels);

        var items = await uow.Notifications.AsNoTracking()
            .Where(n => n.PersonId != null && parents.Contains(n.PersonId.Value) && n.IsSms && n.OTPCode == null)
            .OrderByDescending(n => n.SendAt).ThenByDescending(n => n.Id)
            .Select(n => new { n.PersonId, n.SendAt, n.SentTime, n.FailedTime, n.Canceled, n.Text, n.Mobile,
                Template = n.NotificationTemplate.Title })
            .ToListAsync(ct);

        var rows = items.Select(n =>
        {
            var key = n.Canceled ? "canceled" : n.FailedTime != null ? "failed" : n.SentTime != null ? "sent" : "pending";
            var row = Row(Shamsi(n.SendAt), CustomerProfileRules.HideLinks(n.Text));
            row.Date = n.SendAt.ToShamsiWithTime();
            row.Type = n.Template ?? "پیامک";
            row.FilterType = key;
            row.Recipient = Join(" ", n.PersonId == _family.FatherId ? "پدر" : "مادر", LoyaltyRules.MaskMobile(n.Mobile));
            row.Status = labels[key];
            row.StatusTone = key == "sent" ? "green" : key == "pending" ? "amber" : "red";
            return row;
        }).ToList();
        return new Section(rows, labels);
    }

    // ── Loyalty ────────────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<Section> LoyaltyAsync(CancellationToken ct)
    {
        var id = _family.Id;
        var account = await uow.LoyaltyAccounts.AsNoTracking().Where(a => a.FamilyId == id)
            .Select(a => new { a.CreditBalance, a.PointsBalance }).FirstOrDefaultAsync(ct);
        var entries = await uow.LoyaltyLedgerEntries.AsNoTracking().Where(e => e.FamilyId == id)
            .OrderByDescending(e => e.CreationTime).ThenByDescending(e => e.Id)
            .Select(e => new { e.Type, e.Action, e.Value, e.Note, e.CreationTime })
            .ToListAsync(ct);
        var currency = await CurrencyAsync(ct);

        static string TypeLabel(LoyaltyLedgerTypes t) => t switch
        {
            LoyaltyLedgerTypes.Credit => "اعتبار", LoyaltyLedgerTypes.Points => "امتیاز", _ => "کوپن تخفیف"
        };
        static string ActionLabel(LoyaltyLedgerActions a) => a switch
        {
            LoyaltyLedgerActions.Award => "جایزه", LoyaltyLedgerActions.Issue => "صدور", LoyaltyLedgerActions.Redeem => "مصرف",
            LoyaltyLedgerActions.Adjust => "اصلاح", LoyaltyLedgerActions.Reverse => "برگشت", _ => "انقضا"
        };

        var rows = entries.Select(e =>
        {
            var row = Row(Shamsi(e.CreationTime), e.Note);
            row.Type = TypeLabel(e.Type);
            row.FilterType = LoyaltyRules.Wire(e.Type);
            row.Amount = e.Type switch
            {
                LoyaltyLedgerTypes.Credit => $"{Money(e.Value)} {currency}",
                LoyaltyLedgerTypes.Points => $"{Money(e.Value)} امتیاز",
                _ => $"{e.Value:0.##}٪"
            };
            row.Status = ActionLabel(e.Action);
            row.StatusTone = e.Value >= 0 ? "green" : "amber";
            return row;
        }).ToList();

        var summary = Fields(("موجودی اعتبار", $"{Money(account?.CreditBalance ?? 0)} {currency}"),
            ("امتیاز", (account?.PointsBalance ?? 0).ToString("N0")));
        var labels = Enum.GetValues<LoyaltyLedgerTypes>().ToDictionary(t => LoyaltyRules.Wire(t), TypeLabel);
        return new Section(rows, labels, summary);
    }

    // ── Surveys ────────────────────────────────────────────────────────────────────────────────────────────────────

    private static readonly Dictionary<SurveyInvitationStatus, (string Label, string Tone)> SurveyStatuses = new()
    {
        [SurveyInvitationStatus.Manual] = ("منتظر تأیید", "amber"),
        [SurveyInvitationStatus.Scheduled] = ("زمان‌بندی شده", "neutral"),
        [SurveyInvitationStatus.Queued] = ("در حال ارسال", "neutral"),
        [SurveyInvitationStatus.Sent] = ("ارسال شده", "amber"),
        [SurveyInvitationStatus.Answered] = ("پاسخ داده شده", "green"),
        [SurveyInvitationStatus.Expired] = ("منقضی", "neutral"),
        [SurveyInvitationStatus.Cancelled] = ("لغو شده", "red"),
        [SurveyInvitationStatus.Failed] = ("ارسال ناموفق", "red")
    };

    private async Task<Section> SurveysAsync(CancellationToken ct)
    {
        var id = _family.Id;
        // The invitation token and its protected copy are never selected.
        var items = await (from i in uow.SurveyInvitations.AsNoTracking()
                           join p in uow.Projects.AsNoTracking() on i.ProjectId equals p.Id
                           where p.FamilyId == id
                           select new { i.Id, i.ProjectId, p.Code, i.EventTitle, i.Status, i.CreatedAtUtc, i.SentAtUtc, i.AnsweredAtUtc })
            .ToListAsync(ct);
        var scores = (await (from a in uow.SurveyAnswers.AsNoTracking()
                             join p in uow.Projects.AsNoTracking() on a.ProjectId equals p.Id
                             where p.FamilyId == id
                             select new { a.InvitationId, a.Score }).ToListAsync(ct))
            .ToDictionary(x => x.InvitationId, x => x.Score);

        var rows = items.OrderByDescending(i => i.SentAtUtc ?? i.CreatedAtUtc).ThenByDescending(i => i.Id).Select(i =>
        {
            var at = Local(i.SentAtUtc ?? i.CreatedAtUtc);
            var status = SurveyStatuses.TryGetValue(i.Status, out var s) ? s : ("نامشخص", "neutral");
            var row = Row(Shamsi(at), Join(" - ", "نظرسنجی", i.Code));
            row.Type = i.EventTitle;
            row.FilterType = ((byte)i.Status).ToString();
            row.Score = scores.TryGetValue(i.Id, out var score) && score != null ? $"{score:0.#} از ۵" : null;
            row.Status = status.Item1;
            row.StatusTone = status.Item2;
            row.Project = i.Code;
            row.Details = Fields(("تاریخ پاسخ", i.AnsweredAtUtc is { } answered ? Shamsi(Local(answered)) : null));
            return row.OpenProject(i.ProjectId);
        }).ToList();
        return new Section(rows, SurveyStatuses.ToDictionary(x => ((byte)x.Key).ToString(), x => x.Value.Label));
    }

    // ── Alerts ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static readonly Dictionary<AlertCategory, string> AlertCategories = new()
    {
        [AlertCategory.Finance] = "مالی", [AlertCategory.Project] = "پروژه", [AlertCategory.Photo] = "عکس",
        [AlertCategory.Video] = "فیلم", [AlertCategory.Album] = "آلبوم", [AlertCategory.Track] = "پیگیری",
        [AlertCategory.Schedule] = "نوبت"
    };

    private async Task<Section> AlertsAsync(CancellationToken ct)
    {
        var items = await reader.GetAlertsAsync(_family.Id, _alertViewer.CanSeeFinance, ct);
        var rows = items.Select(a =>
        {
            var row = Row(Shamsi(Local(a.CreatedAtUtc)), a.Title);
            row.Type = AlertCategories.TryGetValue(a.Category, out var category) ? category : "سایر";
            row.FilterType = ((byte)a.Category).ToString();
            row.Staff = a.OwnerName;
            row.Status = a.Status == AlertStatus.Active ? "فعال" : a.Status == AlertStatus.Resolved ? "رفع شده" : "لغو شده";
            row.StatusTone = a.Status == AlertStatus.Active ? "amber" : a.Status == AlertStatus.Resolved ? "green" : "neutral";
            row.Details = Fields(("جزئیات", a.Detail));
            return row;
        }).ToList();
        return new Section(rows, AlertCategories.ToDictionary(x => ((byte)x.Key).ToString(), x => x.Value));
    }

    // ── Timeline ───────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Read-only projection of the source events; <see cref="ProfileRow.FilterType"/> is the source section.</summary>
    private async Task<Section> TimelineAsync(CancellationToken ct)
    {
        var events = new List<ProfileRow>();
        ProfileRow Event(string source, string type, string date, string title, string staff = null)
        {
            var row = Row(date, title);
            row.FilterType = source;
            row.Type = type;
            row.Staff = staff;
            events.Add(row);
            return row;
        }

        Event("family", "عضویت", Shamsi(_family.CreationTime), "ثبت پرونده مشتری");

        foreach (var a in (await AppointmentsAsync(ct)).Rows)
            Event("appointments", a.FilterType == "canceled" ? "نوبت لغوشده" : "نوبت", a.DateKey, a.Title, a.Staff)
                .OpenProject(a.ProjectId);
        foreach (var p in await ProjectInfosAsync(ct))
            Event("projects", "ثبت پروژه", Shamsi(p.CreationTime), Join(" - ", p.Code, p.Title)).OpenProject(p.Id);
        foreach (var f in (await FinanceAsync(ct)).Rows.Where(r => r.StatusTone != "red" && r.FilterType != "discount"))
            Event("finance", f.Type, f.DateKey, Join(" - ", f.Title, f.Amount)).OpenProject(f.ProjectId);

        var id = _family.Id;
        var followups = await uow.TrackDetails.AsNoTracking().Where(d => d.Track.FamilyId == id)
            .Select(d => new { d.Date, d.Desc, Type = d.Track.Type.Title }).ToListAsync(ct);
        foreach (var f in followups)
            Event("followups", "پیگیری", f.Date, Join(" - ", f.Type, f.Desc));

        if (_surveys)
            foreach (var s in (await SurveysAsync(ct)).Rows)
                Event("surveys", "نظرسنجی", s.DateKey, Join(" - ", s.Title, s.Status)).OpenProject(s.ProjectId);

        var rows = events.OrderByDescending(e => e.DateKey, StringComparer.Ordinal).ToList(); // stable for equal days
        return new Section(rows, new()
        {
            ["family"] = "عضویت", ["appointments"] = "نوبت‌ها", ["projects"] = "پروژه‌ها", ["finance"] = "مالی",
            ["followups"] = "پیگیری‌ها", ["surveys"] = "نظرسنجی‌ها"
        });
    }
}
