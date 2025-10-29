using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

public interface ICurrentUserService
{
    long UserId { get; }
    long UserRoleId { get; }
    Roles Role { get; }
    Task<string> GetFullNameAsync(CancellationToken ct);
    bool IsStaffTeam { get; }
}