namespace Studio.Domain.Extentions;

public static class RoleExtentions
{
    public static LoginScope LoginScope(this Roles role) => role switch
    {
        Roles.Admin or Roles.Secretary or Roles.Designer or Roles.Editor => Enums.LoginScope.Full,
        Roles.Photographer or Roles.Videographer => Enums.LoginScope.Limited,
        _ => Enums.LoginScope.None
    };
    /// <summary>A studio can give the role only after the platform admin activated it (<c>TenantFeatureKeys.ForRole</c>).</summary>
    public static bool RequiresActivation(this Roles role) => role is Roles.Reservation or Roles.Reception
        or Roles.PhotoSelection or Roles.Helishot or Roles.Crane or Roles.PhotographerInHospital;
    /// <summary>No longer listed or given to anyone.</summary>
    public static bool IsRetired(this Roles role) => role is Roles.DesignSupervisor or Roles.EditorSupervisor;
    public static bool IsStaffTeam(this Roles role)
    {
        return
            role == Roles.Admin ||
            role == Roles.Secretary;
    }
    public static bool IsDesignTeam(this Roles role)
    {
        return
            role == Roles.Designer;
    }
    public static bool IsEditorTeam(this Roles role)
    {
        return
            role == Roles.Editor;
    }
}