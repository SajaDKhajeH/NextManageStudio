using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Studio.Application.Features.Schedules.Notifications;

/// <summary>Stages Schedule-owned SMS work in the caller's transaction; never sends or saves.</summary>
public interface IScheduleNotifications
{
    Task<IReadOnlyList<ScheduleNotificationSnapshot>> CaptureSchedulesAsync(IReadOnlyCollection<long> scheduleIds, CancellationToken ct);
    Task StageAsync(IReadOnlyList<ScheduleNotificationSnapshot> before,
        IReadOnlyList<ScheduleNotificationSnapshot> after, Guid operationId, CancellationToken ct);
    void DiscardOperation(Guid operationId);
}

public static class ScheduleNotificationLock
{
    public static string For(int tenantId) => $"schedule-notifications:{tenantId}";
}

public enum ScheduleBookingState { Reserved, Confirmed, Canceled }

/// <summary>Immutable before/after values from Schedule, independent of any Project or ProjectTime.</summary>
public sealed record ScheduleNotificationSnapshot(
    long ScheduleId, int TenantId, long FamilyId, long PhotoTopicId,
    string Date, TimeSpan? Time, ScheduleBookingState State, string TopicTitle, string FamilyTitle,
    decimal DepositBalance = 0, bool RequiresDeposit = false)
{
    public bool IsActive => State is ScheduleBookingState.Reserved or ScheduleBookingState.Confirmed;
}

public static class ScheduleNotificationOperations
{
    /// <summary>Per-recipient generation; the applied queue index does not include PersonId.</summary>
    public static Guid ForRecipient(Guid operationId, long personId)
    {
        Span<byte> data = stackalloc byte[24];
        operationId.TryWriteBytes(data);
        BinaryPrimitives.WriteInt64LittleEndian(data[16..], personId);
        return new Guid(SHA256.HashData(data).AsSpan(0, 16));
    }

    public static IReadOnlyList<ScheduleNotificationSnapshot> ApplyDepositDelta(
        IReadOnlyList<ScheduleNotificationSnapshot> before, long scheduleId, decimal delta)
        => before.Select(x => x.ScheduleId != scheduleId ? x : x with
        {
            DepositBalance = x.DepositBalance + delta,
            State = !x.IsActive ? x.State : !x.RequiresDeposit || x.DepositBalance + delta > 0
                ? ScheduleBookingState.Confirmed : ScheduleBookingState.Reserved
        }).ToArray();
}
