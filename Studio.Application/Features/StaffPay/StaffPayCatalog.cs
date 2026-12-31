using Studio.Domain.Enums;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.StaffPay;

using StaffRole = Studio.Domain.Enums.Roles;

/// <summary>Which roles are paid for which work, and in which units the work can be counted.</summary>
public static class StaffPayCatalog
{
    public sealed record Card(byte RoleId, StaffPayWork Work, IReadOnlyList<StaffPayUnit> Units);

    public static readonly IReadOnlyList<StaffRole> PaidRoles =
    [
        StaffRole.Photographer, StaffRole.Videographer, StaffRole.Designer, StaffRole.Editor, StaffRole.Secretary,
        StaffRole.Reservation, StaffRole.Reception, StaffRole.PhotoSelection, StaffRole.Helishot, StaffRole.Crane, StaffRole.PhotographerInHospital
    ];

    /// <summary>A role the platform admin added is paid like the other people of a project time.</summary>
    public static IReadOnlyList<Card> CardsOf(StaffRole role)
    {
        Card Of(StaffPayWork work, params StaffPayUnit[] units) => new((byte)role, work, units);
        return role switch
        {
            StaffRole.Designer => [Of(StaffPayWork.Photo, StaffPayUnit.SelectedPhoto, StaffPayUnit.Job), Of(StaffPayWork.Album, StaffPayUnit.Sheet, StaffPayUnit.Job)],
            StaffRole.Editor => [Of(StaffPayWork.Video, StaffPayUnit.Minute, StaffPayUnit.Job)],
            StaffRole.Reservation => [Of(StaffPayWork.Appointment, StaffPayUnit.Job)],
            StaffRole.PhotoSelection => [Of(StaffPayWork.Time, StaffPayUnit.Job, StaffPayUnit.SelectedPhoto)],
            _ => PaidRoles.Contains(role) || role.IsCustom() ? [Of(StaffPayWork.Time, StaffPayUnit.Job)] : []
        };
    }

    /// <summary>
    /// On the team of a project time these are paid only the amount typed there. A designer or an editor is paid by the rates for
    /// the design or the film itself, so standing on the team too (for the SMS of the ceremony) must not pay that work twice.
    /// </summary>
    public static bool TeamPayIsTypedOnly(StaffRole role) => role is StaffRole.Designer or StaffRole.Editor or StaffRole.Admin;

    /// <summary>The work a row of a project team stands for; null = a retired role, which is not paid.</summary>
    public static StaffPayWork? TeamWork(StaffRole role) => TeamPayIsTypedOnly(role) ? StaffPayWork.Time : CardsOf(role).FirstOrDefault()?.Work;

    public static Card Find(byte roleId, StaffPayWork work) => CardsOf((StaffRole)roleId).FirstOrDefault(x => x.Work == work);
}
