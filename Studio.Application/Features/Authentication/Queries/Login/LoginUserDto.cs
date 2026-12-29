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
    /// <summary>Customers only: how long <see cref="Token"/> works.</summary>
    public int? ExpiresInSeconds { get; set; }
    /// <summary>Multi-role user with sessions on: redeem with <c>Authentication/SelectRole</c> instead of the password.</summary>
    public string LoginTicket { get; set; }
    /// <summary>Set on a refused login: the next attempt for this user name needs a captcha.</summary>
    public bool CaptchaRequired { get; set; }
    /// <summary>The password was right but must be replaced: send <c>Login</c> again with <c>newPassword</c>.</summary>
    public bool PasswordChangeRequired { get; set; }

    /// <summary>The password was right; finish with <c>Authentication/VerifyTwoFactor</c> and the <see cref="LoginTicket"/>.</summary>
    public bool TwoFactorRequired { get; set; }
    /// <summary>With <see cref="TwoFactorRequired"/>: no second factor yet, so set it up with the ticket first.</summary>
    public bool TwoFactorSetupRequired { get; set; }
    /// <summary>Set for an Admin who still has to set it up.</summary>
    public int? TwoFactorGraceDaysLeft { get; set; }
    /// <summary>Sent once when "remember this device" was asked for.</summary>
    public string DeviceToken { get; set; }
    /// <summary>Sent once, after a setup made during sign-in.</summary>
    public List<string> RecoveryCodes { get; set; }
    /// <summary>Platform account: the password was right; send <c>Login</c> again with <c>platformCode</c>.</summary>
    public bool PlatformCodeRequired { get; set; }
    /// <summary>For the token only.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool PlatformMfa { get; set; }
}
public class LoginUserRoleDto
{
    public byte Id { get; set; }
    public long UserRoleId { get; set; }
    public string Title { get; set; }
    public string Name { get; set; }
}