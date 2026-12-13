using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Execution;
using Studio.Domain.Enums;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Execution;

public static class ExecutionCapabilities
{
    public static async Task<bool> IsEnabledAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => await uow.Settings.AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.ExecutionTeamEnabled)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) == "1";

    /// <summary>Admin, or a user-role that was granted the report page.</summary>
    public static async Task<bool> CanViewPerformanceAsync(IStudioUnitOfWork uow, ICurrentUserService user, CancellationToken ct)
    {
        if (user.Role == Domain.Enums.Roles.Admin)
            return true;
        var userRoleId = user.UserRoleId;
        return await uow.Permissions.AsNoTracking()
            .AnyAsync(x => x.UserRoleId == userRoleId && x.PageId == (short)Pages.PersonnelPerformance, ct);
    }

    /// <summary>The <c>executionTeamV1</c> object of <c>/Setting/FormDefaults</c>.</summary>
    public static async Task<ExecutionCapability> BuildAsync(IStudioUnitOfWork uow, IReadOnlyDictionary<string, string> settings,
        ICurrentUserService user, CancellationToken ct)
    {
        var admin = user.Role == Domain.Enums.Roles.Admin;
        var capability = new ExecutionCapability
        {
            Enabled = settings.GetValueOrDefault(SettingKeys.ExecutionTeamEnabled) == "1",
            CanManageCatalog = admin,
            CanManageEligibility = admin,
            CanViewPerformance = await CanViewPerformanceAsync(uow, user, ct)
        };
        if (!capability.Enabled)
            return capability;

        capability.CanAssign = ExecutionRules.IsCoreStaff(user.Role);
        capability.TransitionConfirmationEnabled = true;

        var roles = await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).ToListAsync(ct);
        // The catalog of names is only needed by someone who can pick from it.
        var eligible = capability.CanAssign ? await ExecutionPeople.EligibleByRoleAsync(uow, ct) : [];
        capability.Roles = roles.Select(x => new ExecutionRoleOption
        {
            Id = x.Id,
            Title = x.Title,
            Active = x.Active,
            Required = x.Required,
            Visible = x.Visible,
            ProjectTypeIds = ExecutionRules.Ids(x.ProjectTypeIds),
            People = eligible.GetValueOrDefault(x.Id) ?? []
        }).ToList();

        var legacy = ExecutionOrder.Effective([], ExecutionRules.Ids(settings.GetValueOrDefault(SettingKeys.ProjectTeamRoleOrder)),
            await ExecutionOrder.ItemsAsync(uow, ct));
        var stored = ExecutionOrder.Read(settings.GetValueOrDefault(SettingKeys.ExecutionTeamOrder));
        capability.Order = stored.Concat(legacy).Distinct().ToList();

        var reservation = roles.FirstOrDefault(x => x.SystemKey == ExecutionRole.ReservationKey && x.Active);
        if (reservation == null)
        {
            capability.Reservation = new ReservationCapability();
            return capability;
        }
        var people = eligible.GetValueOrDefault(reservation.Id) ?? [];
        capability.Reservation = new ReservationCapability
        {
            Enabled = true,
            CanAssign = capability.CanAssign,
            People = people,
            // A text hint only: the signed-in user is never selected automatically.
            SuggestedPersonnelTitle = people.FirstOrDefault(x => x.Id == user.UserId)?.Title
        };
        return capability;
    }
}
