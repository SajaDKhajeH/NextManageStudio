namespace Studio.Application.Features.Execution;

/// <summary>
/// Execution roles are retired: people are put on a project time through their own role (<c>ProjectStaff</c>). What was
/// recorded before stays for the performance report, and a time with confirmed work still cannot be removed.
/// </summary>
public static class ExecutionAssignments
{
    public const string RemovedTimeMessage = "تایمی که انجام فعالیت در آن تأیید شده قابل حذف نیست";

    public static async Task<bool> HasActivityAsync(IStudioUnitOfWork uow, IReadOnlyCollection<long> timeIds, CancellationToken ct)
        => timeIds.Count > 0 && await uow.ExecutionActivities.AnyAsync(x => timeIds.Contains(x.ProjectTimeId), ct);
}
