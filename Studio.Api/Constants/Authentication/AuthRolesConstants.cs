namespace Studio.Api.Constants.Authentication;

public static class AuthRolesConstants
{
    /// <summary>
    /// for tenants management( برای اینکه خودمون تننت ها را مدیریت کنیم و تننت جدید اضافه کنیم )
    /// </summary>
    public const string SystemAdmin = "SystemAdmin";
    public const string Admin = "Admin";
    public const string Secretary = "Secretary";
    public const string CoreStaffs = $"{Admin},{Secretary}";
    public const string Designer = "Designer";
    public const string DesignTeam = Designer;
    public const string Editor = "Editor";
    public const string EditTeam = Editor;
    /// <summary>Limited login: only <c>LimitedAccess</c> decides what they reach, whatever other lists name them.</summary>
    public const string FieldTeam = "Photographer,Videographer";
    public const string AllStaffs = $"{Admin},{Secretary},{EditTeam},{DesignTeam}";
    public const string Customer = "Customer";
}
