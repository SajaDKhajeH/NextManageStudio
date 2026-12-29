using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Schedules.Notifications;

/// <summary>
/// One appointment message as it applies to one photo topic. It is built only from the topic's
/// <see cref="ProjectTypeNotificationTemplate"/> row (or the catalog defaults when the topic has none) — the global
/// <see cref="NotificationTemplate"/> table plays no part in appointment messages.
/// </summary>
public sealed record ScheduleMessageSetting(
    string Key, string TemplateText, bool Active, bool SendToFather, bool SendToMother, int SendHoursToEvent);

/// <summary>What the BasicData settings screen shows for a message and what applies when a topic has no row yet.</summary>
public sealed record ScheduleMessageDefinition(
    string Key, string Title, string Keywords, string DefaultText, bool TextOnly = false, int DefaultHours = 0);

public static class ScheduleMessageCatalog
{
    /// <summary>
    /// Queue marker (not a setting) of the deposit payment link SMS that staff send from the payment popup. Its text is
    /// typed in the popup (default: <see cref="NotificationTemplateKeys.DepositPaymentReminder"/>).
    /// </summary>
    public const string DepositLinkKind = "DepositPaymentLink";

    public const int DefaultReminderHours = 24;

    public static readonly IReadOnlyList<ScheduleMessageDefinition> All =
    [
        new(NotificationTemplateKeys.ScheduleReminder, "یادآوری نوبت", ScheduleReminder.Keys.GetAllKeys + CustomerPanelLink.Keyword,
            "سلام {{عنوان خانواده}} عزیز! 🌺  دوست داشتیم یادآوری کنیم که نوبت شما در آتلیه ما در تاریخ {{تاریخ نوبت}} و ساعت {{ساعت نوبت}} تنظیم شده است.  لطفاً ۱۰ دقیقه زودتر به آتلیه تشریف بیارید تا همه چیز به بهترین شکل ممکن آماده باشه.  خیلی منتظریم که شما رو ببینیم و لحظات خاصی رو ثبت کنیم! 🚀",
            DefaultHours: DefaultReminderHours),
        new(NotificationTemplateKeys.AfterReservSchedule, "پس از رزرو نوبت", ScheduleNotify.Keys.GetAllKeysForReserv + CustomerPanelLink.Keyword,
            "سلام {{عنوان خانواده}} عزیز! 🌟  نوبت شما با موفقیت ثبت شد.  اطلاعات نوبت: - تاریخ: {{تاریخ نوبت}} - ساعت: {{ساعت نوبت}}  ممنون که به ما اعتماد کردید. خیلی منتظریم روز نوبت ببینیمتون و بهترین لحظات رو کنار هم رقم بزنیم.   هر سوالی هم داشتید با ما در تماس باشید! 📞"),
        new(NotificationTemplateKeys.DepositPaymentReminder, "یادآور پرداخت بیعانه", PayUrl.Keys.GetAllPayScheduleUrlKeys,
            "سلام {{عنوان خانواده}} عزیز  لطفا برای تایید نهایی نوبت از طریق لینک زیر مبلغ {{مبلغ}} را پرداخت کنید {{لینک}}  با تشکر",
            TextOnly: true),
        new(NotificationTemplateKeys.DepositPaymentExpired, "لغو نوبت و منقضی شدن لینک پرداخت بیعانه", ScheduleNotify.Keys.GetAllKeysForReserv,
            "سلام {{عنوان خانواده}} عزیز، به دلیل عدم پرداخت بیعانه، نوبت شما در تاریخ {{تاریخ نوبت}} ساعت {{ساعت نوبت}} لغو شد.",
            TextOnly: true),
        new(ScheduleReminder.ScheduleTimeChangedKey, "تغییر زمان نوبت", ScheduleReminder.Keys.GetAllKeys + CustomerPanelLink.Keyword,
            "سلام {{عنوان خانواده}} عزیز\r\nزمان نوبت شما به تاریخ {{تاریخ نوبت}} و ساعت {{ساعت نوبت}} تغییر کرد"),
        new(ScheduleReminder.ScheduleFinalizedKey, "قطعی شدن نوبت", ScheduleReminder.Keys.GetAllKeys + CustomerPanelLink.Keyword,
            "سلام {{عنوان خانواده}} عزیز\r\nنوبت شما در تاریخ {{تاریخ نوبت}} و ساعت {{ساعت نوبت}} قطعی شد")
    ];

    public static ScheduleMessageDefinition Find(string key) => All.FirstOrDefault(x => x.Key == key);

    /// <summary>Title shown in the queue grid; <see cref="DepositLinkKind"/> is not a setting but still has a name.</summary>
    public static string TitleOf(string key)
        => key == DepositLinkKind ? "لینک پرداخت بیعانه" : Find(key)?.Title ?? key;

    /// <summary>The setting that applies for a topic: its own row, otherwise the defaults (switched off).</summary>
    public static ScheduleMessageSetting Effective(string key, ProjectTypeNotificationTemplate row)
    {
        var definition = Find(key);
        if (definition == null)
            return null;
        var text = string.IsNullOrWhiteSpace(row?.TemplateText) ? definition.DefaultText : row.TemplateText;
        if (definition.TextOnly)
            return new ScheduleMessageSetting(key, text, true, true, true, 0);
        var hours = key == NotificationTemplateKeys.ScheduleReminder ? row?.SendHoursToEvent ?? definition.DefaultHours : 0;
        return new ScheduleMessageSetting(key, text, row?.Active ?? false, row?.SendToFather ?? true, row?.SendToMother ?? true, hours);
    }
}

public static class ScheduleMessageResolvers
{
    /// <summary>The appointment's own photo topic decides (bookings without a project included).</summary>
    public static async Task<ScheduleMessageSetting> ResolveScheduleMessageAsync(
        this IStudioUnitOfWork uow, string key, long scheduleId, bool onlyActive, CancellationToken ct)
    {
        var photoTopicId = await uow.Schedules.AsNoTracking().Where(x => x.Id == scheduleId)
            .Select(x => (long?)x.PhotoTopicId).SingleOrDefaultAsync(ct);
        if (photoTopicId == null)
            return null;
        var row = await uow.ProjectTypeNotificationTemplates.AsNoTracking()
            .Where(x => x.Key == key && x.ProjectTypeId == photoTopicId.Value)
            .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
        var setting = ScheduleMessageCatalog.Effective(key, row);
        return setting == null || onlyActive && !setting.Active ? null : setting;
    }

    /// <summary>Batch form for staging: active messages only, per schedule, two queries in total.</summary>
    public static async Task<Dictionary<long, Dictionary<string, ScheduleMessageSetting>>> ResolveScheduleMessagesAsync(
        this IStudioUnitOfWork uow, IReadOnlyCollection<string> keys,
        IReadOnlyDictionary<long, long> schedulePhotoTopics, CancellationToken ct)
    {
        var topicIds = schedulePhotoTopics.Values.Distinct().ToArray();
        var rows = await uow.ProjectTypeNotificationTemplates.AsNoTracking()
            .Where(x => keys.Contains(x.Key) && topicIds.Contains(x.ProjectTypeId))
            .OrderBy(x => x.Id).ToListAsync(ct);
        var result = new Dictionary<long, Dictionary<string, ScheduleMessageSetting>>();
        foreach (var schedule in schedulePhotoTopics)
        {
            var settings = new Dictionary<string, ScheduleMessageSetting>();
            foreach (var key in keys)
            {
                var setting = ScheduleMessageCatalog.Effective(key,
                    rows.FirstOrDefault(x => x.Key == key && x.ProjectTypeId == schedule.Value));
                if (setting is { Active: true })
                    settings.Add(key, setting);
            }
            result.Add(schedule.Key, settings);
        }
        return result;
    }
}
