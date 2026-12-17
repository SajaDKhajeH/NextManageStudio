namespace Studio.Shared.Constants;

/// <summary>Custom JWT claim types issued at login and read by the request pipeline / current-user service.</summary>
public static class StudioClaimTypes
{
    public const string UserId = "UserId";
    public const string UserRoleId = "UserRoleId";
    public const string FullName = "FullName";

    /// <summary>Tenant the token was issued for; requests resolved to another tenant are rejected.</summary>
    public const string TenantId = "TenantId";

    /// <summary>Server-side session of a staff token; a revoked session ends the token.</summary>
    public const string SessionId = "sid";

    /// <summary>Support session: user name of the platform admin acting as the token's user.</summary>
    public const string ImpersonatedBy = "imp_by";

    /// <summary>Support session: present when changes are allowed, not only reading.</summary>
    public const string ImpersonationWrite = "imp_write";

    /// <summary>Platform token whose sign-in included a second factor.</summary>
    public const string PlatformMfa = "platform_mfa";
}
