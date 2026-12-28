using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>
/// Keeps the team rows (and their fees) that a project save did not send. A person who was deactivated, lost the role or
/// was deleted, and a role whose column is not shown, cannot be drawn by the form, so their absence is not a removal.
/// </summary>
public static class ProjectTeamRetention
{
    /// <summary>
    /// Adds to <paramref name="incoming"/> the stored rows of <paramref name="stored"/> it lacks, unless they were removed on purpose.
    /// </summary>
    /// <param name="removedIds">Rows the user removed. <c>null</c> = a client that does not say (a page cached before this
    /// field existed): then only a row it could show, <paramref name="shownUserRoleIds"/>, counts as removed.</param>
    /// <param name="shownUserRoleIds">User-roles every version of the form can show: active person, active role, team column.</param>
    public static void KeepUnsent(ProjectTime stored, ProjectTime incoming, IReadOnlyCollection<long> removedIds,
        IReadOnlySet<long> shownUserRoleIds)
    {
        var sent = incoming.Staffs.Select(x => x.Id).ToHashSet();
        foreach (var row in (stored.Staffs ?? []).Where(x => x.Id != 0 && !sent.Contains(x.Id)))
        {
            var removed = removedIds?.Contains(row.Id) ?? shownUserRoleIds.Contains(row.StaffUserRoleId);
            if (!removed)
                incoming.Staffs.Add(new ProjectStaff
                {
                    Id = row.Id,
                    TenantId = row.TenantId,
                    ProjectTimeId = row.ProjectTimeId,
                    StaffUserRoleId = row.StaffUserRoleId,
                    Fee = row.Fee,
                    NoPay = row.NoPay
                });
        }
    }

    /// <summary>The user-roles behind the stored rows that the form can show.</summary>
    public static async Task<HashSet<long>> ShownUserRoleIdsAsync(IStudioUnitOfWork uow, IEnumerable<ProjectTime> times, CancellationToken ct)
    {
        var ids = times.SelectMany(x => x.Staffs ?? []).Select(x => x.StaffUserRoleId).Distinct().ToList();
        if (ids.Count == 0)
            return [];
        var columns = TeamColumns.Select(x => (byte)x).ToList();
        return (await uow.UserRoles.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.Active && x.User.Active && columns.Contains(x.RoleId))
            .Select(x => x.Id).ToListAsync(ct)).ToHashSet();
    }

    /// <summary>The columns of the form versions that do not send the removed rows.</summary>
    private static readonly Domain.Enums.Roles[] TeamColumns =
    [
        Domain.Enums.Roles.Photographer, Domain.Enums.Roles.Videographer, Domain.Enums.Roles.Secretary,
        Domain.Enums.Roles.Helishot, Domain.Enums.Roles.Crane
    ];
}
