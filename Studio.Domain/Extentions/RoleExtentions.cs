namespace Studio.Domain.Extentions;

public static class RoleExtentions
{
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