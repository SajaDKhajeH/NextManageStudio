using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>
/// Who may read and type the team's fees of a project: Admin and Secretary. Everybody else opens and saves the project
/// without them, and their save leaves the stored fees as they are.
/// </summary>
public static class ProjectFeeAccess
{
    public static bool CanSee(ICurrentUserService user) => user.Role is Domain.Enums.Roles.Admin or Domain.Enums.Roles.Secretary;

    /// <summary>
    /// Settles the fee and «بدون دستمزد» of every sent team row. <paramref name="stored"/> is the saved time, null for a new
    /// one. Call before the unsent rows are added back.
    /// </summary>
    public static void Apply(ICurrentUserService user, ProjectTimeModel model, ProjectTime stored, ProjectTime incoming)
    {
        var canSee = CanSee(user);
        var rows = stored?.Staffs?.Where(x => !x.Deleted).ToList() ?? [];
        foreach (var (sent, row) in (model.Team ?? []).Zip(incoming.Staffs))
        {
            // Removed and added again is a new row of the same person.
            var before = rows.FirstOrDefault(x => x.Id == row.Id && x.StaffUserRoleId == row.StaffUserRoleId)
                ?? rows.FirstOrDefault(x => x.StaffUserRoleId == row.StaffUserRoleId);
            if (!canSee)
            {
                row.Fee = before?.Fee ?? IranianMoney.Empty;
                row.NoPay = before?.NoPay ?? false;
            }
            else if (sent.NoPay == null && row.Fee.Amount == 0)
            {
                row.NoPay = before?.NoPay ?? false; // a page cached before the choice existed
            }
        }
    }
}
