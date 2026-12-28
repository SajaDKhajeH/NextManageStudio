using System.Linq.Expressions;
using Studio.Application.Common.Abstractions;
using Studio.Application.Notifications.Placeholders;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Occasions;

public sealed record OccasionTemplate(long Id, int TenantId, string Key, string Text, bool SendToFather, bool SendToMother, int LeadDays);

/// <summary>One greeting to one person. <see cref="OccasionKey"/> names the occasion itself, so it is greeted only once.</summary>
public sealed record OccasionSms(long PersonId, string Mobile, string OccasionKey, Dictionary<NotificationPlaceholder, string> Values);

/// <summary>
/// Finds who a greeting template (parents' birthdays, a child's month and year anniversaries, the wedding anniversary) is due for.
/// Runs outside a request: the tenant filter is bypassed and every query names its tenant.
/// </summary>
public sealed class OccasionSmsPlanner(IStudioUnitOfWork uow)
{
    private sealed class FamilyRow
    {
        public long Id { get; init; }
        public string Title { get; init; }
        public long? FatherId { get; init; }
        public string FatherFirstName { get; init; }
        public string FatherLastName { get; init; }
        public string FatherMobile { get; init; }
        public string FatherBirthDate { get; init; }
        public long? MotherId { get; init; }
        public string MotherFirstName { get; init; }
        public string MotherLastName { get; init; }
        public string MotherMobile { get; init; }
        public string MotherBirthDate { get; init; }
        public string MarriageDate { get; init; }
    }

    private static readonly Expression<Func<Family, FamilyRow>> ToRow = f => new FamilyRow
    {
        Id = f.Id,
        Title = f.Title,
        FatherId = f.FatherId,
        FatherFirstName = f.Father.FirstName,
        FatherLastName = f.Father.LastName,
        FatherMobile = f.Father.Mobile,
        FatherBirthDate = f.Father.BirthDate,
        MotherId = f.MotherId,
        MotherFirstName = f.Mother.FirstName,
        MotherLastName = f.Mother.LastName,
        MotherMobile = f.Mother.Mobile,
        MotherBirthDate = f.Mother.BirthDate,
        MarriageDate = f.MarriageDate
    };

    /// <summary>Greetings due on <paramref name="today"/> (studio local day), including those already sent.</summary>
    public async Task<List<OccasionSms>> DueAsync(OccasionTemplate template, DateTime today, CancellationToken ct)
    {
        today = today.Date;
        // The parents' own birthdays have no lead time; other values are clamped in case of old data.
        var lead = OccasionRules.AllowsLeadDays(template.Key) ? Math.Clamp(template.LeadDays, 0, OccasionRules.MaxLeadDays) : 0;
        var months = OccasionRules.MonthsInWindow(today, lead);
        var families = uow.Families.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == template.TenantId && !x.Deleted && x.Active);

        if (template.Key == NotificationTemplateKeys.FatherBirthDate)
        {
            // The message is about the father himself, so it is never redirected to the mother (and the reverse below).
            if (!template.SendToFather)
                return [];
            var rows = await families.Where(x => x.FatherId != null && months.Contains(x.Father.BirthDate.Substring(5, 2)))
                .Select(ToRow).ToListAsync(ct);
            return Birthdays(rows, x => (x.FatherId, x.FatherMobile, x.FatherBirthDate), today);
        }

        if (template.Key == NotificationTemplateKeys.MotherBirthDate)
        {
            if (!template.SendToMother)
                return [];
            var rows = await families.Where(x => x.MotherId != null && months.Contains(x.Mother.BirthDate.Substring(5, 2)))
                .Select(ToRow).ToListAsync(ct);
            return Birthdays(rows, x => (x.MotherId, x.MotherMobile, x.MotherBirthDate), today);
        }

        if (template.Key == NotificationTemplateKeys.WeddingAnniversary)
        {
            var rows = await families.Where(x => months.Contains(x.MarriageDate.Substring(5, 2))).Select(ToRow).ToListAsync(ct);
            return rows.SelectMany(x => OccasionRules.AnniversaryYear(x.MarriageDate, today, lead) is { } year
                ? ToParents(template, x, $"wedding:{x.Id}:y{year}", null) : []).ToList();
        }

        if (!NotificationTemplateKeys.Mahgard.All.Contains(template.Key))
            return [];

        var month = OccasionRules.MonthOf(template.Key);
        var query = uow.Children.IgnoreQueryFilters().AsNoTracking().Where(c => c.TenantId == template.TenantId && !c.Deleted);
        if (month is { } n)
        {
            // Rough range (a Jalali month has 29 to 31 days); the exact day is decided below.
            var from = today.AddDays(-31 * n);
            var to = today.AddDays(lead - 29 * n);
            query = query.Where(c => c.BirthDateMiladi >= from && c.BirthDateMiladi <= to);
        }
        else
        {
            query = query.Where(c => months.Contains(c.BirthDate.Substring(5, 2)));
        }

        var children = await query.Select(c => new { c.Id, c.FamilyId, c.FirstName, c.BirthDate }).ToListAsync(ct);
        var due = new List<(long Id, long FamilyId, string Name, string Occasion)>();
        foreach (var c in children)
        {
            if (month is { } m)
            {
                if (OccasionRules.IsMonthAnniversaryDue(c.BirthDate, m, today, lead))
                    due.Add((c.Id, c.FamilyId, c.FirstName, $"child:{c.Id}:m{m}"));
            }
            else if (OccasionRules.AnniversaryYear(c.BirthDate, today, lead) is { } year)
            {
                due.Add((c.Id, c.FamilyId, c.FirstName, $"child:{c.Id}:y{year}"));
            }
        }
        if (due.Count == 0)
            return [];

        var familyIds = due.Select(x => x.FamilyId).Distinct().ToList();
        var parents = await families.Where(x => familyIds.Contains(x.Id)).Select(ToRow).ToDictionaryAsync(x => x.Id, ct);
        return due.Where(x => parents.ContainsKey(x.FamilyId))
            .SelectMany(x => ToParents(template, parents[x.FamilyId], x.Occasion, x.Name)).ToList();
    }

    private static List<OccasionSms> Birthdays(List<FamilyRow> rows, Func<FamilyRow, (long? Id, string Mobile, string BirthDate)> person,
        DateTime today)
    {
        var result = new List<OccasionSms>();
        foreach (var row in rows)
        {
            var (id, mobile, birthDate) = person(row);
            if (mobile.IsValidMobile() && OccasionRules.AnniversaryYear(birthDate, today, 0) is { } year)
                result.Add(new OccasionSms(id!.Value, mobile, $"person:{id}:y{year}", Values(row, null)));
        }
        return result;
    }

    /// <summary>The template's father/mother choice, with the usual fallback to the other parent's mobile.</summary>
    private static IEnumerable<OccasionSms> ToParents(OccasionTemplate template, FamilyRow family, string occasion, string childName)
        => ParentRecipientResolver.Resolve(template.SendToFather, template.SendToMother,
                new ParentRecipientResolver.Parent(family.FatherId, family.FatherMobile),
                new ParentRecipientResolver.Parent(family.MotherId, family.MotherMobile))
            .Select(x => new OccasionSms(x.PersonId!.Value, x.Mobile, occasion, Values(family, childName)));

    private static Dictionary<NotificationPlaceholder, string> Values(FamilyRow family, string childName) => new()
    {
        [NotificationPlaceholder.FamilyTitle] = family.Title,
        [NotificationPlaceholder.FatherName] = $"{family.FatherFirstName} {family.FatherLastName}".Trim(),
        [NotificationPlaceholder.MotherName] = $"{family.MotherFirstName} {family.MotherLastName}".Trim(),
        [NotificationPlaceholder.ChildName] = childName?.Trim() ?? string.Empty
    };
}
