namespace Studio.Domain.Extentions;

public static class RoleExtentions
{
    public static LoginScope LoginScope(this Roles role) => role switch
    {
        Roles.Admin or Roles.Secretary or Roles.Designer or Roles.Editor => Enums.LoginScope.Full,
        // Until their holders are converted to designer / editor.
        Roles.DesignSupervisor or Roles.EditorSupervisor => Enums.LoginScope.Full,
        Roles.Photographer or Roles.Videographer => Enums.LoginScope.Limited,
        _ => Enums.LoginScope.None
    };
    public static bool IsStaffTeam(this Roles role)
    {
        return
            role == Roles.Admin ||
            role == Roles.Secretary;
    }
    public static bool IsDesignTeam(this Roles role)
    {
        return
            role == Roles.Designer ||
            role == Roles.DesignSupervisor;
    }
    public static bool IsEditorTeam(this Roles role)
    {
        return
            role == Roles.Editor ||
            role == Roles.EditorSupervisor;
    }
}