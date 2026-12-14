namespace Studio.Application.Features.Authentication.Sessions;

public class StaffTokenDto
{
    public string Token { get; set; }

    /// <summary>Null when the client already holds the newer one (a parallel refresh).</summary>
    public string RefreshToken { get; set; }

    /// <summary>Time left until the session ends whatever the activity.</summary>
    public int RefreshExpiresInSeconds { get; set; }

    public string FullName { get; set; }
    public string Role { get; set; }
}
