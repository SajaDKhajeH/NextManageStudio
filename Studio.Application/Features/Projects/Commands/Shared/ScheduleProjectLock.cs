namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>
/// Application-lock name for linking schedules to projects (APP-104). One lock per tenant and day, shared by
/// CreateProject and CreateProjectsForDaySchedules, so a schedule can neither be linked twice nor get two projects.
/// </summary>
public static class ScheduleProjectLock
{
    public static string For(int tenantId, string shamsiDate) => $"schedule-project:{tenantId}:{shamsiDate}";
}
