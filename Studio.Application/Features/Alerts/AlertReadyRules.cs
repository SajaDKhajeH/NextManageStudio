using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>
/// The rules every studio finds in its Alert Center (owner's list of 2026-12-30). Nothing starts by itself: the module is off
/// until the manager switches it on, no rule sends SMS, and a studio whose Alert Center is already on gets a new ready-made
/// rule switched off. The numbers are only a start; the manager edits them. Rules cannot be deleted, so «no rule of this condition»
/// means the studio has not received it yet.
/// </summary>
public static class AlertReadyRules
{
    private const AlertRecipients Office = AlertRecipients.Admin | AlertRecipients.Secretary;
    private const AlertRecipients OfficeAndWorker = Office | AlertRecipients.Owner;

    private sealed record Ready(string Condition, string Title, int Hours, AlertPriority Priority, AlertRecipients Recipients);

    private static readonly Ready[] All =
    [
        new("photo_due", "نزدیک تحویل عکس", 48, AlertPriority.Normal, OfficeAndWorker),
        new("photo_overdue", "گذشته از تحویل عکس", 0, AlertPriority.Important, OfficeAndWorker),
        new("video_due", "نزدیک تحویل فیلم", 48, AlertPriority.Normal, OfficeAndWorker),
        new("video_overdue", "گذشته از تحویل فیلم", 0, AlertPriority.Important, OfficeAndWorker),
        new("album_due", "نزدیک تحویل آلبوم", 48, AlertPriority.Normal, OfficeAndWorker),
        new("album_overdue", "گذشته از تحویل آلبوم", 0, AlertPriority.Important, OfficeAndWorker),
        new("project_no_due", "تاریخ تحویل ثبت نشده", 24, AlertPriority.Normal, Office),
        new("project_correction", "پروژه برگشته برای اصلاح", 0, AlertPriority.Important, OfficeAndWorker),
        new("project_no_team", "تیم اجرایی مشخص نشده", 72, AlertPriority.Important, Office),
        new("project_ready_step", "آمادهٔ تحویل ولی تحویل نشده", 336, AlertPriority.Normal, Office),
        new("track_overdue", "پیگیری عقب‌افتاده", 24, AlertPriority.Important, Office),
        new("schedule_no_deposit", "بیعانهٔ پرداخت‌نشده", 24, AlertPriority.Important, Office),
        new("site_request_unreviewed", "درخواست وب‌سایت بررسی‌نشده", 2, AlertPriority.Important, Office),
        new("finance_debt_last_project", "بدهی مشتری", 720, AlertPriority.Important, AlertRecipients.Admin),
        new("finance_cheque_due", "نزدیک سررسید چک", 72, AlertPriority.Normal, AlertRecipients.Admin),
        new("finance_cheque_overdue", "چک سررسیدگذشته", 0, AlertPriority.Important, AlertRecipients.Admin),
        new("finance_cheque_bounced", "چک برگشتی", 0, AlertPriority.Critical, AlertRecipients.Admin),
    ];

    /// <summary>New rows for the conditions the studio has no rule of.</summary>
    /// <param name="moduleOn">The Alert Center of the studio is on already: a rule it never saw must not start calling people.</param>
    public static List<AlertRule> Missing(IReadOnlyCollection<string> existing, bool moduleOn, DateTime now)
        => All.Where(x => !existing.Contains(x.Condition)).Select(x =>
        {
            var info = AlertCatalog.Find(x.Condition);
            return new AlertRule
            {
                Title = x.Title, Condition = x.Condition, Category = info.Category, ThresholdHours = x.Hours,
                MinDebtAmount = info.Money ? 0 : null, Priority = x.Priority, Recipients = x.Recipients,
                Enabled = !moduleOn && !info.TypeRequired && !info.StageRequired, // those two wait for the manager's choice
                CreatedAtUtc = now, UpdatedAtUtc = now,
            };
        }).ToList();
}
