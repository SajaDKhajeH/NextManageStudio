using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Notifications;

/// <summary>An active staff account that may be an alert recipient.</summary>
/// <param name="OwnOnly">A designer or editor (without a secretary role that may view): only alerts of their own work.</param>
public sealed record AlertStaff(long UserId, bool IsAdmin, string Mobile, bool CanView, bool CanSeeFinance, bool OwnOnly = false);

/// <summary>Pure rules: who is notified, and when a text may go out.</summary>
public static class AlertNotificationRules
{
    /// <summary>
    /// Recipients of one alert, using the SAME visibility rule as the Alert Center (so nobody is texted about something
    /// they cannot open): Admin when the rule lists Admin or the alert escalated; Secretary when the rule lists Secretary and
    /// they hold the view permission (and the finance permission for finance alerts); the responsible user when the rule
    /// lists Owner and they may view alerts. Staff without a valid mobile number are skipped.
    /// </summary>
    public static List<AlertStaff> Recipients(Alert alert, AlertRule rule, IEnumerable<AlertStaff> staff)
    {
        var flags = rule.Recipients;
        bool Owns(AlertStaff s) => flags.HasFlag(AlertRecipients.Owner)
                                   && (alert.OwnerUserId == s.UserId || alert.OwnerUserIds?.Contains($",{s.UserId},") == true);
        var result = new List<AlertStaff>();
        foreach (var s in staff)
        {
            if (string.IsNullOrWhiteSpace(s.Mobile))
                continue;
            var allowed = s.IsAdmin
                ? flags.HasFlag(AlertRecipients.Admin) || alert.Escalated
                : s.CanView && (alert.Category != AlertCategory.Finance || s.CanSeeFinance)
                  && ((flags.HasFlag(AlertRecipients.Secretary) && !s.OwnOnly) || Owns(s));
            if (s.IsAdmin && Owns(s))
                allowed = true;
            if (allowed)
                result.Add(s);
        }
        return result;
    }

    public static string Key(AlertOutboxKind kind, long alertId, long userId, long discriminator = 0) => kind switch
    {
        AlertOutboxKind.Initial => $"i:{alertId}:{userId}",
        AlertOutboxKind.Escalation => $"e:{alertId}:{userId}",
        AlertOutboxKind.Reminder => $"r:{alertId}:{userId}:{discriminator}",
        _ => $"d:{discriminator}:{userId}",
    };

    /// <summary>Number of the reminder round (1, 2, …): the same round always yields the same key, so a retry cannot double-send.</summary>
    public static long ReminderRound(Alert alert, AlertRule rule, DateTime now)
        => rule.ReminderHours <= 0 ? 0 : (long)((now - alert.CreatedAtUtc).TotalHours / rule.ReminderHours);

    /// <summary>Quiet hours in studio-local time; the window may wrap midnight. Start == end means "never quiet".</summary>
    public static bool IsQuiet(TimeOnly local, TimeOnly start, TimeOnly end)
        => start == end ? false : start < end ? local >= start && local < end : local >= start || local < end;

    /// <summary>The first instant (UTC) at or after <paramref name="nowUtc"/> that is outside quiet hours.</summary>
    public static DateTime NextAllowedUtc(DateTime nowUtc, TimeOnly start, TimeOnly end)
    {
        var local = AlertTime.ToTehran(nowUtc);
        if (!IsQuiet(TimeOnly.FromDateTime(local), start, end))
            return nowUtc;
        var endToday = local.Date + end.ToTimeSpan();
        var next = endToday > local ? endToday : endToday.AddDays(1);
        return AlertTime.FromTehranWall(next);
    }

    /// <summary>Start (UTC) of the studio-local day containing <paramref name="nowUtc"/>.</summary>
    public static DateTime LocalDayStartUtc(DateTime nowUtc) => AlertTime.FromTehranWall(AlertTime.ToTehran(nowUtc).Date);

    /// <summary>Bounded back-off after a failed attempt: 1, 5, 15, 60 minutes, then give up.</summary>
    public static TimeSpan? Backoff(int attemptsSoFar) => attemptsSoFar switch
    {
        1 => TimeSpan.FromMinutes(1),
        2 => TimeSpan.FromMinutes(5),
        3 => TimeSpan.FromMinutes(15),
        4 => TimeSpan.FromMinutes(60),
        _ => null,
    };

    public const int MaxAttempts = 5;
}

/// <summary>
/// SMS texts. Deliberately generic: no customer name, amount or any financial detail — staff open the authenticated Alert
/// Center to read the facts.
/// </summary>
public static class AlertSmsMessages
{
    public static string Build(AlertOutboxKind kind, string host, int digestCount = 0)
    {
        var link = string.IsNullOrWhiteSpace(host) ? "" : $"\nhttps://{host}/AlertCenter.aspx";
        return kind switch
        {
            AlertOutboxKind.Initial => "هشدار جدید در مرکز هشدارها ثبت شد. برای مشاهده وارد شوید." + link,
            AlertOutboxKind.Reminder => "یادآوری: یک هشدار رسیدگی‌نشده در مرکز هشدارها دارید." + link,
            AlertOutboxKind.Escalation => "یک هشدار به شما ارجاع شد. لطفاً مرکز هشدارها را بررسی کنید." + link,
            _ => $"خلاصه روزانه: {digestCount} هشدار فعال در مرکز هشدارها دارید." + link,
        };
    }
}
