namespace Studio.Application.Features.Authentication.Queries.Login;

public class LoginUserDto
{
    public long Id { get; set; }
    public string UserName { get; set; }
    public string FullName { get; set; }
    public List<LoginUserRoleDto> Roles { get; set; }
    public string Token { get; set; }
    /// <summary>Null unless staff sessions are on.</summary>
    public string RefreshToken { get; set; }
    public int? RefreshExpiresInSeconds { get; set; }
    /// <summary>Multi-role user with sessions on: redeem with <c>Authentication/SelectRole</c> instead of the password.</summary>
    public string LoginTicket { get; set; }
    /// <summary>Set on a refused login: the next attempt for this user name needs a captcha.</summary>
    public bool CaptchaRequired { get; set; }
}
public class LoginUserRoleDto
{
    public byte Id { get; set; }
    public long UserRoleId { get; set; }
    public string Title { get; set; }
    public string Name { get; set; }
}