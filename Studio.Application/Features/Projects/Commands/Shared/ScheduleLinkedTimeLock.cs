using Studio.Application.Features.Settings.StudioSettings;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>
/// The "lock schedule-linked project time fields" rule, shared by every project write path. A time is linked only when
/// its persisted <see cref="ProjectTime.ScheduleId"/> is set — never inferred from matching values or from the client.
/// Protected: date, start time, location, hall and the appointment duration (minutes).
/// </summary>
public static class ScheduleLinkedTimeLock
{
    public const string DeleteMessage = "تایم متصل به نوبت طبق تنظیمات مجموعه قابل حذف نیست.";
    public const string ChangeMessage = "اطلاعات زمانی تایم متصل به نوبت (تاریخ، ساعت، لوکیشن، سالن، مدت زمان) طبق تنظیمات مجموعه قابل ویرایش نیست.";
    public const string SettingChangedMessage = "تنظیمات قفل تایم‌ها در این فاصله تغییر کرده است. صفحه را دوباره بارگذاری کنید.";
    public const string ScheduleMismatchMessage = "اطلاعات زمانی تایم با نوبت انتخاب‌شده (تاریخ، ساعت، لوکیشن، سالن، مدت زمان) یکسان نیست.";

    /// <summary>Settings-save lock name: serializes a project save with a change of the setting.</summary>
    public static string SettingLockName(int tenantId) => $"studio-settings:{tenantId}";

    public static Task<bool> IsEnabledAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => StudioSettingsStore.LockScheduleLinkedTimeFieldsAsync(uow, tenantId, ct);

    /// <summary>Appointment duration compared as the stored value: no duration and 0 are the same.</summary>
    private static int Minutes(int? duration) => duration ?? 0;

    /// <summary>Jalali date compared by its numbers, so <c>1405/1/5</c> and <c>1405/01/05</c> are the same day.</summary>
    private static string Day(string date)
    {
        var parts = (date ?? "").Trim().Split('/');
        return parts.All(p => int.TryParse(p, out _)) ? string.Join("/", parts.Select(p => int.Parse(p))) : date;
    }

    /// <summary>The editor works with <c>HH:mm</c>; seconds are not part of the protected value.</summary>
    private static double? Minute(TimeSpan? time) => time.HasValue ? Math.Floor(time.Value.TotalMinutes) : null;

    public static bool SameProtectedValues(ProjectTime a, ProjectTime b)
        => Day(a.Date) == Day(b.Date)
           && Minute(a.Time) == Minute(b.Time)
           && a.LocationId == b.LocationId
           && a.HallId == b.HallId
           && Minutes(a.Duration) == Minutes(b.Duration);

    public static bool SameSlot(ProjectTime time, Schedule schedule)
        => Day(time.Date) == Day(schedule.Date)
           && Minute(time.Time) == Minute(schedule.Time)
           && time.HallId == (schedule.HallId ?? 0);

    /// <param name="hallLocationId">The location the hall belongs to; the appointment's own location is accepted too.</param>
    public static bool MatchesSchedule(ProjectTime time, Schedule schedule, long hallLocationId)
        => Day(time.Date) == Day(schedule.Date)
           && Minute(time.Time) == Minute(schedule.Time)
           && (time.LocationId == hallLocationId || time.LocationId == schedule.LocationId)
           && time.HallId == (schedule.HallId ?? 0)
           && Minutes(time.Duration) == Math.Max(schedule.Duration, 0);

    /// <summary>
    /// Compares a project update with the persisted times. Call it before the tracked times are touched.
    /// Every persisted linked time must still be present (same id) with unchanged protected values.
    /// </summary>
    public static Result CheckUpdate(IEnumerable<ProjectTime> persisted, IReadOnlyCollection<ProjectTime> incoming)
    {
        foreach (var time in persisted.Where(x => x.ScheduleId != null))
        {
            var next = incoming.FirstOrDefault(x => x.Id == time.Id);
            if (next == null)
                return Result.Invalid(DeleteMessage);
            if (!SameProtectedValues(time, next))
                return Result.Invalid(ChangeMessage);
        }
        return Result.Ok();
    }
}
