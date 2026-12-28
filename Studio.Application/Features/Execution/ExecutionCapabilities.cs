using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Roles;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Execution;

public static class ExecutionCapabilities
{
    /// <summary>Admin, or a user-role that was granted the report page.</summary>
    public static async Task<bool> CanViewPerformanceAsync(IStudioUnitOfWork uow, ICurrentUserService user, CancellationToken ct)
    {
        if (user.Role == Domain.Enums.Roles.Admin)
            return true;
        var userRoleId = user.UserRoleId;
        return await uow.Permissions.AsNoTracking()
            .AnyAsync(x => x.UserRoleId == userRoleId && x.PageId == (short)Pages.PersonnelPerformance, ct);
    }

    /// <summary>
    /// Who can be named as the reservation performer of an appointment: the active holders of the Reservation role, where
    /// the studio has it.
    /// </summary>
    public static async Task<ExecutionCapability> BuildAsync(IStudioUnitOfWork uow, ICurrentUserService user, CancellationToken ct)
    {
        if (!await RoleActivation.IsAvailableAsync(uow, Domain.Enums.Roles.Reservation, ct))
            return new ExecutionCapability { Reservation = new ReservationCapability() };

        var canAssign = ExecutionRules.IsCoreStaff(user.Role);
        // The names are only needed by someone who can pick from them.
        var people = canAssign ? await Schedules.ReservationPerformer.PeopleAsync(uow, ct) : [];
        return new ExecutionCapability
        {
            Reservation = new ReservationCapability
            {
                Enabled = true,
                CanAssign = canAssign,
                People = people,
                // A text hint only: the signed-in user is never selected automatically.
                SuggestedPersonnelTitle = people.FirstOrDefault(x => x.Id == user.UserId)?.Title
            }
        };
    }
}
