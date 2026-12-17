using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

public interface ICurrentUserService
{
    long UserId { get; }
    long UserRoleId { get; }
    /// <summary>The server-side session of the token, when it has one.</summary>
    Guid? SessionId => null;
    /// <summary>The platform admin acting as this user; null for the user's own session.</summary>
    string ImpersonatorUserName => null;
    Roles Role { get; }
    Task<string> GetFullNameAsync(CancellationToken ct);
    /// <summary>
    /// Role is Roles.Admin or Roles.Secretary;
    /// </summary>
    bool IsStaffTeam { get; }
}