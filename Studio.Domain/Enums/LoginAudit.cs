namespace Studio.Domain.Enums;

/// <summary>How the person proved who they are. Persisted as a byte — never renumber.</summary>
public enum LoginMethods : byte
{
    /// <summary>Staff: user name + password (Authentication/Login).</summary>
    Password = 1,
    /// <summary>Customer: mobile number + one-time code (Authentication/VerifyOTP).</summary>
    Otp = 2
}

/// <summary>
/// What happened to a sign-in attempt. The client only ever sees a generic message for the "credential" failures;
/// the precise reason is kept here, for administrators. Persisted as a byte — never renumber.
/// </summary>
public enum LoginOutcomes : byte
{
    /// <summary>Credentials were valid and a token was issued.</summary>
    Succeeded = 1,
    /// <summary>Credentials were valid but the user holds several roles; a token is issued on the next call with SelectedRole.</summary>
    RoleSelectionRequired = 2,
    /// <summary>No such user / customer in the tenant.</summary>
    UnknownUser = 3,
    /// <summary>Known user, wrong password.</summary>
    WrongPassword = 4,
    /// <summary>Credentials were valid but the account is deactivated.</summary>
    AccountInactive = 5,
    /// <summary>Credentials were valid but the user has no active role (or not the selected one).</summary>
    NoActiveRole = 6,
    /// <summary>The requested SelectedRole is not a role name.</summary>
    InvalidRole = 7,
    /// <summary>OTP sign-in: the code is wrong, expired, already used, or the attempts are exhausted.</summary>
    InvalidOtp = 8,
    /// <summary>Refused before the password was checked: a captcha was missing or wrong, or the name is paused.</summary>
    Throttled = 9,
    /// <summary>The password was right; a second factor is asked for.</summary>
    SecondFactorRequired = 10,
    /// <summary>The password was right but the second-factor code was wrong, used or refused.</summary>
    WrongSecondFactor = 11,
    /// <summary>The password was right but has to be replaced before the sign-in can finish.</summary>
    PasswordChangeRequired = 12,
    /// <summary>Not a sign-in attempt: the row records a <see cref="SecurityEvents"/> (AUTH 5).</summary>
    SecurityEvent = 13
}

/// <summary>
/// Account events kept in the same log (AUTH 5). They are never counted as sign-ins or failed attempts. Stored as
/// numbers: never renumber.
/// </summary>
public enum SecurityEvents : byte
{
    PasswordChanged = 1,
    PasswordResetBySms = 2,
    PasswordSetByAdmin = 3,
    PasswordSetByPlatform = 4,
    TwoFactorEnabled = 5,
    TwoFactorDisabled = 6,
    TwoFactorResetByAdmin = 7,
    TwoFactorResetByPlatform = 8,
    RecoveryCodesRegenerated = 9,
    SessionRevoked = 10,
    SessionRevokedByAdmin = 11,
    SignedOutEverywhere = 12,
    SignedOutEverywhereByAdmin = 13,
    RefreshTokenReused = 14,
    /// <summary>The password or second-factor guessing limit paused the account.</summary>
    AccountPaused = 15
}
