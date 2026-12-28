using Studio.Application.Dtos;
using Studio.Application.Features.Roles;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules;

using StaffRole = Studio.Domain.Enums.Roles;

/// <summary>
/// The person who took an appointment's booking (<c>Schedule.ReservationPersonnelId</c>): somebody with the Reservation
/// role, who also joins the team of the project time made for that appointment.
/// </summary>
public static class ReservationPerformer
{
    public const string InvalidMessage = "مسئول رزرواسیون انتخاب‌شده مجاز نیست";
    private const byte RoleId = (byte)StaffRole.Reservation;

    public static async Task<List<ItemComboBoxDto>> PeopleAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => (await uow.UserRoles.AsNoTracking()
                .Where(x => x.RoleId == RoleId && x.Active && x.User.Active)
                .Select(x => new { x.UserId, x.User.FirstName, x.User.LastName }).Distinct()
                .OrderBy(x => x.FirstName).ThenBy(x => x.LastName).ToListAsync(ct))
            .Select(x => new ItemComboBoxDto { Id = x.UserId, Title = $"{x.FirstName} {x.LastName}".Trim() }).ToList();

    /// <summary>Validates a newly chosen performer.</summary>
    public static async Task<bool> IsSelectableAsync(IStudioUnitOfWork uow, long userId, CancellationToken ct)
        => await RoleActivation.IsAvailableAsync(uow, StaffRole.Reservation, ct)
           && await uow.UserRoles.AnyAsync(x => x.UserId == userId && x.RoleId == RoleId && x.Active && x.User.Active, ct);

    /// <summary>
    /// Puts each appointment's performer on the team of its time, without a fee. A time that already has somebody for
    /// reservation is left alone, so a retry adds nothing. The times must be tracked with their <c>Staffs</c> loaded and
    /// have their ids; the caller saves.
    /// </summary>
    public static async Task ApplyAsync(IStudioUnitOfWork uow, IReadOnlyCollection<ProjectTime> times, CancellationToken ct)
    {
        var linked = times.Select(x => (Time: x, ScheduleId: x.ScheduleId ?? x.Schedule?.Id)).Where(x => x.ScheduleId != null).ToList();
        if (linked.Count == 0 || !await RoleActivation.IsAvailableAsync(uow, StaffRole.Reservation, ct))
            return;

        var scheduleIds = linked.Select(x => x.ScheduleId.Value).ToList();
        var performers = await uow.Schedules.AsNoTracking()
            .Where(x => scheduleIds.Contains(x.Id) && !x.IsCanceled && x.ReservationPersonnelId != null)
            .Select(x => new { x.Id, UserId = x.ReservationPersonnelId.Value }).ToListAsync(ct);
        if (performers.Count == 0)
            return;
        // Whoever had the role when the booking was taken still did it.
        var holders = await uow.UserRoles.AsNoTracking().Where(x => x.RoleId == RoleId)
            .Select(x => new { x.Id, x.UserId, x.Active }).ToListAsync(ct);
        var holderIds = holders.Select(x => x.Id).ToHashSet();

        foreach (var (time, scheduleId) in linked)
        {
            var userId = performers.FirstOrDefault(x => x.Id == scheduleId)?.UserId;
            var userRole = holders.Where(x => x.UserId == userId).OrderByDescending(x => x.Active).ThenBy(x => x.Id).FirstOrDefault();
            time.Staffs ??= [];
            if (userRole != null && !time.Staffs.Any(x => !x.Deleted && holderIds.Contains(x.StaffUserRoleId)))
                time.Staffs.Add(new ProjectStaff { TenantId = time.TenantId, ProjectTimeId = time.Id, StaffUserRoleId = userRole.Id, Fee = IranianMoney.Empty });
        }
    }

    /// <summary>
    /// After the performer of an appointment changed: takes the previous one off its time, unless they have a fee there,
    /// and adds the new one. The caller saves.
    /// </summary>
    public static async Task ReplaceAsync(IStudioUnitOfWork uow, long scheduleId, long? previousUserId, CancellationToken ct)
    {
        var times = await uow.ProjectTimes.Include(x => x.Staffs).Where(x => x.ScheduleId == scheduleId).ToListAsync(ct);
        if (previousUserId != null)
        {
            var previous = await HolderIdsAsync(uow, previousUserId, ct);
            foreach (var time in times)
                foreach (var row in time.Staffs.Where(x => previous.Contains(x.StaffUserRoleId) && x.Fee.Amount == 0 && !x.NoPay).ToList())
                    time.Staffs.Remove(row);
        }
        await ApplyAsync(uow, times, ct);
    }

    /// <summary>User-roles that stand for reservation, of one person or (null) of everybody.</summary>
    public static async Task<HashSet<long>> HolderIdsAsync(IStudioUnitOfWork uow, long? userId, CancellationToken ct)
        => (await uow.UserRoles.AsNoTracking().Where(x => x.RoleId == RoleId && (userId == null || x.UserId == userId))
            .Select(x => x.Id).ToListAsync(ct)).ToHashSet();
}
