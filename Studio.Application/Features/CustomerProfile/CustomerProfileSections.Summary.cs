using Studio.Domain.Enums;

namespace Studio.Application.Features.CustomerProfile;

/// <summary>Overview, family, occasions and insights.</summary>
public partial class GetCustomerProfileSectionQueryHandler
{
    private sealed record Parent(long Id, string FirstName, string LastName, string Mobile, string BirthDate, bool SurveyOptOut);

    private sealed record Kid(long Id, string FirstName, Gender Gender, string BirthDate, string Hospital);

    private sealed record FamilyDetails(string Tel, string Address, string Description, string MarriageDate, bool RequireSettlement,
        long? DiscoveryMethodId, long CreatedById);

    private async Task<(Parent Father, Parent Mother, List<Kid> Children)> MembersAsync(CancellationToken ct)
    {
        var ids = new[] { _family.FatherId, _family.MotherId }.Where(x => x != null).Select(x => x.Value).ToList();
        var parents = await uow.Persons.AsNoTracking().Where(p => ids.Contains(p.Id))
            .Select(p => new Parent(p.Id, p.FirstName, p.LastName, p.Mobile, p.BirthDate, p.SurveyOptOut))
            .ToListAsync(ct);
        var children = await uow.Children.AsNoTracking().Where(c => c.FamilyId == _family.Id).OrderBy(c => c.Id)
            .Select(c => new Kid(c.Id, c.FirstName, c.Gender, c.BirthDate, c.Hospital.Title))
            .ToListAsync(ct);
        return (parents.FirstOrDefault(p => p.Id == _family.FatherId), parents.FirstOrDefault(p => p.Id == _family.MotherId), children);
    }

    private Task<FamilyDetails> DetailsAsync(CancellationToken ct)
        => uow.Families.AsNoTracking().Where(f => f.Id == _family.Id)
            .Select(f => new FamilyDetails(f.Tel, f.Address, f.Description, f.MarriageDate, f.RequireSettlementForMediaApproval,
                f.DiscoveryMethodId, f.CreatedById))
            .FirstAsync(ct);

    private async Task<List<ProfileOccasion>> OccasionsAsync(CancellationToken ct)
    {
        var (father, mother, children) = await MembersAsync(ct);
        var today = Today;
        var items = new List<ProfileOccasion>
        {
            CustomerProfileRules.Occasion("تولد مادر", Join(" ", mother?.FirstName, mother?.LastName), mother?.BirthDate, today),
            CustomerProfileRules.Occasion("تولد پدر", Join(" ", father?.FirstName, father?.LastName), father?.BirthDate, today),
            CustomerProfileRules.Occasion("سالگرد ازدواج", _family.Title, (await DetailsAsync(ct)).MarriageDate, today)
        };
        items.AddRange(children.Select(c => CustomerProfileRules.Occasion("تولد فرزند", c.FirstName, c.BirthDate, today)));
        return items.Where(x => x != null).OrderBy(x => x.DaysUntil).ThenBy(x => x.PersonLabel, StringComparer.Ordinal).ToList();
    }

    /// <summary>The family that referred this one (loyalty club only).</summary>
    private async Task<ProfileRelation> ReferrerAsync(CancellationToken ct)
    {
        if (!_loyalty)
            return null;
        var id = _family.Id;
        var referrer = await (from r in uow.LoyaltyReferrals.AsNoTracking()
                              join f in uow.Families.AsNoTracking() on r.ReferrerFamilyId equals f.Id
                              where r.ReferredFamilyId == id && r.ReferrerFamilyId != id
                              orderby r.Id
                              select new { f.Id, f.Title }).FirstOrDefaultAsync(ct);
        return referrer == null ? null : new ProfileRelation(referrer.Id, referrer.Title, true);
    }

    private IQueryable<Domain.Entities.Loyalty.LoyaltyReferral> Referrals()
    {
        var id = _family.Id;
        return uow.LoyaltyReferrals.AsNoTracking()
            .Where(r => r.ReferrerFamilyId == id && r.ReferredFamilyId != id && uow.Families.Any(f => f.Id == r.ReferredFamilyId));
    }

    private async Task<ProfileOverview> OverviewAsync(CancellationToken ct)
    {
        var (father, mother, _) = await MembersAsync(ct);
        var details = await DetailsAsync(ct);
        var appointments = (await AppointmentsAsync(ct)).Rows;
        var followups = (await FollowupsAsync(ct)).Rows;
        var timeline = (await TimelineAsync(ct)).Rows;

        var next = appointments.Where(a => a.FilterType == "upcoming").Take(2)
            .Select(a => new ProfileEvent("appointments", a.Title, a.Date, a.Location))
            .Concat(followups.Where(f => !string.IsNullOrEmpty(f.Due)).OrderBy(f => f.Due, StringComparer.Ordinal).Take(2)
                .Select(f => new ProfileEvent("followups", f.Title, f.Due, "پیگیری بعدی")))
            .ToList();

        var insights = new List<ProfileEvent>();
        if (_alertViewer != null)
        {
            var active = (await reader.GetAlertsAsync(_family.Id, _alertViewer.CanSeeFinance, ct)).Count(a => a.Status == AlertStatus.Active);
            if (active > 0)
                insights.Add(new ProfileEvent("alerts", "هشدار فعال", null, $"{active} هشدار فعال برای این مشتری ثبت شده است."));
        }

        return new ProfileOverview(_family.Id)
        {
            Contacts = Fields(
                (Join(" ", "موبایل مادر", mother?.FirstName), mother?.Mobile),
                (Join(" ", "موبایل پدر", father?.FirstName), father?.Mobile),
                ("تلفن", details.Tel), ("نشانی", details.Address)),
            NextActions = next,
            RecentEvents = timeline.Take(6).Select(e => new ProfileEvent(e.FilterType, e.Type, e.Date, e.Title)).ToList(),
            Insights = insights,
            CustomerInsights = new ProfileCustomerInsights(await ReferrerAsync(ct),
                _loyalty ? await Referrals().CountAsync(ct) : null),
            UpcomingOccasions = (await OccasionsAsync(ct)).Take(3).ToList()
        };
    }

    private async Task<ProfileFamily> FamilyAsync(CancellationToken ct)
    {
        var (father, mother, children) = await MembersAsync(ct);
        var details = await DetailsAsync(ct);
        var source = details.DiscoveryMethodId == null ? null
            : await uow.Items.AsNoTracking().Where(x => x.Id == details.DiscoveryMethodId).Select(x => x.Title).FirstOrDefaultAsync(ct);
        var creator = await uow.Persons.AsNoTracking().Where(p => p.Id == details.CreatedById)
            .Select(p => new { p.FirstName, p.LastName }).FirstOrDefaultAsync(ct);
        var tags = await uow.FamilyTags.AsNoTracking().Where(x => x.FamilyId == _family.Id && x.Tag != null)
            .OrderBy(x => x.Tag.Group.Priority).ThenBy(x => x.Tag.Priority).ThenBy(x => x.TagId)
            .Select(x => x.Tag.Group.Title + ": " + x.Tag.Title).ToListAsync(ct);

        var groups = new List<ProfileGroup>();
        void Member(string label, Parent p)
        {
            if (p == null)
                return;
            var fields = Fields(("نام", Join(" ", p.FirstName, p.LastName)), ("موبایل", p.Mobile), ("تاریخ تولد", p.BirthDate),
                ("پیامک نظرسنجی", p.SurveyOptOut ? "مایل به دریافت نیست" : null));
            if (fields.Count > 0)
                groups.Add(new ProfileGroup(label, fields));
        }

        Member("مادر", mother);
        Member("پدر", father);
        groups.AddRange(children.Select(c => new ProfileGroup(Join(" ", "فرزند", c.FirstName),
            Fields(("جنسیت", c.Gender == Gender.Female ? "دختر" : c.Gender == Gender.Male ? "پسر" : null),
                ("تاریخ تولد", c.BirthDate), ("بیمارستان", c.Hospital)))));
        groups.Add(new ProfileGroup("اطلاعات خانواده", Fields(
            ("عنوان", _family.Title), ("تلفن", details.Tel), ("نشانی", details.Address), ("تاریخ ازدواج", details.MarriageDate),
            ("منبع آشنایی", source), ("معرف", (await ReferrerAsync(ct))?.Title), ("برچسب‌ها", Join("، ", tags.ToArray())),
            ("تاریخ عضویت", Shamsi(_family.CreationTime)), ("ثبت‌کننده", Join(" ", creator?.FirstName, creator?.LastName)),
            ("تأیید فایل‌ها پس از تسویه", details.RequireSettlement ? "بله" : "خیر"), ("توضیحات", details.Description))));
        return new ProfileFamily(_family.Id, groups);
    }

    private async Task<ProfileInsights> InsightsAsync(int pageIndex, int pageSize, CancellationToken ct)
    {
        var id = _family.Id;
        var details = await DetailsAsync(ct);
        var total = 0;
        var referrals = new List<ProfileReferral>();
        if (_loyalty)
        {
            total = await Referrals().CountAsync(ct);
            var page = await Referrals()
                .OrderByDescending(r => r.CreationTime).ThenByDescending(r => r.Id)
                .Skip((int)Math.Min((long)(pageIndex - 1) * pageSize, total)).Take(pageSize)
                .Select(r => new { r.ReferredFamilyId, r.ReferredFamily.Title, r.CreationTime, r.Status })
                .ToListAsync(ct);
            referrals = page.Select(r =>
            {
                var (label, tone) = r.Status switch
                {
                    LoyaltyReferralStatuses.Rewarded => ("پاداش داده شده", "green"),
                    LoyaltyReferralStatuses.Eligible => ("واجد شرایط", "green"),
                    LoyaltyReferralStatuses.Rejected => ("رد شده", "red"),
                    LoyaltyReferralStatuses.Reversed => ("برگشت خورده", "red"),
                    _ => ("در انتظار", "amber")
                };
                return new ProfileReferral(r.ReferredFamilyId, r.Title, Shamsi(r.CreationTime), label, tone, true);
            }).ToList();
        }

        var appointments = (await AppointmentsAsync(ct)).Rows;
        var projects = (await ProjectInfosAsync(ct)).Where(p => !p.IsFailed).ToList();
        var services = projects.SelectMany(p => p.Types.Distinct().Select(t => (Type: t, p.Id)))
            .GroupBy(x => x.Type)
            .Select(g => new ProfileService(g.Key, g.Select(x => x.Id).Distinct().Count()))
            .OrderByDescending(s => s.ProjectCount).ThenBy(s => s.Title, StringComparer.Ordinal).ToList();

        var satisfaction = new List<ProfileField>();
        if (_surveys)
        {
            var scores = await (from a in uow.SurveyAnswers.AsNoTracking()
                                join p in uow.Projects.AsNoTracking() on a.ProjectId equals p.Id
                                where p.FamilyId == id && a.Score != null
                                select a.Score.Value).ToListAsync(ct);
            if (scores.Count > 0)
                satisfaction = Fields(("پاسخ‌های امتیازی", scores.Count.ToString()), ("میانگین امتیاز", $"{scores.Average():0.#} از ۵"));
        }

        // A complaint counts only when a follow-up case was really opened for a survey answer (never from a low score alone).
        var cases = await (from f in uow.SurveyFollowups.AsNoTracking()
                           join p in uow.Projects.AsNoTracking() on f.ProjectId equals p.Id
                           where p.FamilyId == id && f.TrackingCaseId != null
                           orderby f.Id descending
                           select f.TrackingCaseId.Value).ToListAsync(ct);
        var complaints = new List<ProfileField>();
        if (cases.Count > 0)
        {
            var latestId = cases[0];
            var latest = await uow.Tracks.AsNoTracking().Where(t => t.Id == latestId)
                .Select(t => new { t.IsCaseClosed }).FirstOrDefaultAsync(ct);
            complaints = Fields(("پرونده‌های رسیدگی", cases.Distinct().Count().ToString()),
                ("وضعیت آخرین پرونده", latest == null ? null : latest.IsCaseClosed ? "بسته" : "در حال رسیدگی"));
        }

        return new ProfileInsights(id)
        {
            Referrer = await ReferrerAsync(ct),
            Referrals = referrals,
            ReferralTotalCount = total,
            Preferences = Fields(("یادداشت خانواده", details.Description)),
            // Real attendance is not recorded, so no "last visit" is derived from appointments.
            ActivitySummary = Fields(("تاریخ عضویت", Shamsi(_family.CreationTime)), ("آخرین مراجعه حضوری", "ثبت نمی‌شود"),
                ("نوبت بعدی", appointments.FirstOrDefault(a => a.FilterType == "upcoming")?.Date),
                ("پروژه‌های معتبر", projects.Count.ToString())),
            Services = services,
            SatisfactionSummary = satisfaction,
            ComplaintSummary = complaints
        };
    }
}
