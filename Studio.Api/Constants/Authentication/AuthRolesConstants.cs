namespace Studio.Api.Constants.Authentication;
public static class AuthRolesConstants
{
    public const string Admin = "Admin";
    public const string Secretary = "Secretary";
    public const string CoreStaffs = $"{Admin},{Secretary}";
    public const string Designer = "Designer";
    public const string DesignSupervisor = "DesignSupervisor";
    public const string DesignTeam = $"{Designer},{DesignSupervisor}";
    public const string Editor = "Editor";
    public const string EditorSupervisor = "EditorSupervisor";
    public const string EditTeam = $"{Editor},{EditorSupervisor}";
    public const string AllStaffs = $"{Admin},{Secretary},{EditTeam},{DesignTeam}";
}
