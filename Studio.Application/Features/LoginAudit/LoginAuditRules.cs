using Studio.Domain.Enums;

namespace Studio.Application.Features.LoginAudit;

/// <summary>Definitions shared by the sign-in report queries.</summary>
public static class LoginAuditRules
{
    public const int MaxPageSize = 100;
    public const int DefaultSummaryDays = 30;
    /// <summary>Upper bound of a summary period; keeps the day-by-day series (and its query) small.</summary>
    public const int MaxSummaryDays = 366;
    public const int TopSourcesCount = 10;

    /// <summary>
    /// Attempts that were refused. <see cref="LoginOutcomes.RoleSelectionRequired"/>,
    /// <see cref="LoginOutcomes.SecondFactorRequired"/> and <see cref="LoginOutcomes.PasswordChangeRequired"/> are neither
    /// a success (no token yet) nor a failure (the credentials were right), so they are in neither list.
    /// </summary>
    public static readonly LoginOutcomes[] FailedOutcomes =
    [
        LoginOutcomes.UnknownUser,
        LoginOutcomes.WrongPassword,
        LoginOutcomes.AccountInactive,
        LoginOutcomes.NoActiveRole,
        LoginOutcomes.InvalidRole,
        LoginOutcomes.InvalidOtp,
        LoginOutcomes.Throttled,
        LoginOutcomes.WrongSecondFactor
    ];

    public static bool IsFailure(LoginOutcomes outcome) => FailedOutcomes.Contains(outcome);

    /// <summary>Clamps the requested 0-based page to the allowed range.</summary>
    public static (int PageIndex, int PageSize) NormalizePaging(int pageIndex, int pageSize)
        => (Math.Max(0, pageIndex), Math.Clamp(pageSize, 1, MaxPageSize));
}
