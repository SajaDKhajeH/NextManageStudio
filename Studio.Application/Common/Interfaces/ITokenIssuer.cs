using Studio.Application.Features.Authentication.Queries.Login;

namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Issues the access token for an authenticated user in one role (API-01: token issuance moved out of the controller).
/// Implemented by the API's JWT helper.
/// </summary>
public interface ITokenIssuer
{
    string IssueToken(LoginUserDto user, LoginUserRoleDto role);
}
