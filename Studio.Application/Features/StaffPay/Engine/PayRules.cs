using Studio.Domain.Enums;

namespace Studio.Application.Features.StaffPay.Engine;

/// <summary>Finds the one rule that pays a work.</summary>
public sealed class PayRules(IEnumerable<PayRule> rules)
{
    private readonly ILookup<(byte, StaffPayWork, long?, long?), PayRule> _rules =
        rules.ToLookup(x => (x.RoleId, x.Work, x.UserId, x.ProjectTypeId));

    /// <summary>
    /// The most specific rule in force on <paramref name="day"/>: person and project type, person, role and project type, role.
    /// Of several project types the leading one that has a rule decides.
    /// </summary>
    public PayRule Find(byte roleId, StaffPayWork work, long? userId, IReadOnlyList<long> typeIds, string day)
    {
        foreach (var user in userId == null ? new long?[] { null } : [userId, null])
            foreach (var type in typeIds.Select(x => (long?)x).Append(null))
            {
                var rule = InForce(_rules[(roleId, work, user, type)], day);
                if (rule != null && rule.Method != StaffPayMethod.SameAsGeneral)
                    return rule;
            }
        return null;
    }

    public static PayRule InForce(IEnumerable<PayRule> versions, string day)
        => versions.Where(x => string.CompareOrdinal(x.EffectiveFrom, day) <= 0).MaxBy(x => x.EffectiveFrom, StringComparer.Ordinal);

    /// <summary>
    /// Splits <paramref name="quantity"/>, which follows <paramref name="before"/> already counted this month, over the
    /// tiers. Each rate applies to its own part only.
    /// </summary>
    public static List<PaySegment> Split(PayRule rule, decimal before, decimal quantity)
    {
        var percent = rule.Method == StaffPayMethod.Percent;
        var tiers = new List<PayTier> { new(0, rule.Rate) };
        tiers.AddRange(rule.Tiers.OrderBy(x => x.Above));
        var segments = new List<PaySegment>();
        for (var i = 0; i < tiers.Count; i++)
        {
            var from = Math.Max(tiers[i].Above, before);
            var to = i + 1 < tiers.Count ? Math.Min(tiers[i + 1].Above, before + quantity) : before + quantity;
            if (to > from)
                segments.Add(new PaySegment(to - from, tiers[i].Rate, (to - from) * tiers[i].Rate / (percent ? 100 : 1)));
        }
        return segments;
    }
}
