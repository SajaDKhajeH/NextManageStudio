using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Issues the access token for an authenticated user in one role (API-01: token issuance moved out of the controller).
/// Implemented by the API's JWT helper.
/// </summary>
public interface ITokenIssuer
{
    string IssueToken(LoginUserDto user, LoginUserRoleDto role);

    /// <summary>A staff access token that is valid only while its session is (AUTH 1).</summary>
    string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc);

    /// <summary>A session token of a platform admin acting as <paramref name="user"/>.</summary>
    string IssueImpersonationToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc,
        string platformUserName, bool allowWrite) => throw new NotSupportedException();
}
