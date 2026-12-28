using Studio.Application.Features.Execution;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Entities.StaffPay;
using Studio.Shared.Extentions;
using System.Globalization;
using System.Text.Json;

namespace Studio.Application.Features.StaffPay;

/// <summary>Dates, months, money units and the stored JSON of staff pay.</summary>
public static class StaffPayText
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] Months =
        ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];

    public sealed record ClipAmount(long ClipTypeId, decimal Amount);

    public static string Today() => ExecutionRules.Day(DateTime.UtcNow);

    /// <summary>A real Persian day as "1405/10/01", or null.</summary>
    public static string Day(string value)
    {
        var day = ExecutionRules.Normalize(value?.ToEnglishNumber());
        var parts = day.Split('/');
        if (day.Length != 10 || parts.Length != 3 || !parts.All(x => x.All(char.IsAsciiDigit)))
            return null;
        var (year, month, date) = (int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
        return year is >= 1300 and <= 1500 && month is >= 1 and <= 12 && date >= 1
               && date <= new PersianCalendar().GetDaysInMonth(year, month) ? day : null;
    }

    /// <summary>A month as "1405/10", or null.</summary>
    public static string Month(string value) => Day($"{value?.Trim()}/01")?[..7];

    public static string LastDay(string month)
        => $"{month}/{new PersianCalendar().GetDaysInMonth(int.Parse(month[..4]), int.Parse(month[5..])):00}";

    public static string MonthTitle(string month) => $"{Months[int.Parse(month[5..]) - 1]} {month[..4]}";

    /// <summary>An amount typed while the studio counted in the other unit.</summary>
    public static decimal Money(decimal amount, bool isToman, bool wantToman)
        => isToman == wantToman ? amount : isToman ? amount * 10 : amount / 10;

    public static List<PayTier> Tiers(StaffPayRule rule) => Read<PayTier>(rule.TiersJson);
    public static List<ClipAmount> Clips(StaffPayRule rule) => Read<ClipAmount>(rule.ClipAmountsJson);
    public static string Write<T>(IReadOnlyCollection<T> list) => list is { Count: > 0 } ? JsonSerializer.Serialize(list, Json) : null;
    private static List<T> Read<T>(string json) => string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<T>>(json, Json);

    public static PayRule ToRule(StaffPayRule x, bool isToman)
    {
        decimal Money(decimal amount) => StaffPayText.Money(amount, x.IsToman, isToman);
        var percent = x.Method == Domain.Enums.StaffPayMethod.Percent;
        return new PayRule
        {
            Id = x.Id, RoleId = x.RoleId, Work = x.Work, UserId = x.UserId, ProjectTypeId = x.ProjectTypeId, EffectiveFrom = x.EffectiveFrom,
            Method = x.Method, Unit = x.Unit, Rate = percent ? x.Rate : Money(x.Rate), PercentBase = x.PercentBase, EarnWhen = x.EarnWhen,
            ProjectStatusId = x.ProjectStatusId,
            // The limits of a percentage are money, its rates are not; per unit it is the other way round.
            Tiers = Tiers(x).Select(t => percent ? new PayTier(Money(t.Above), t.Rate) : new PayTier(t.Above, Money(t.Rate))).OrderBy(t => t.Above).ToList(),
            ClipAmounts = Clips(x).ToDictionary(c => c.ClipTypeId, c => Money(c.Amount))
        };
    }
}
