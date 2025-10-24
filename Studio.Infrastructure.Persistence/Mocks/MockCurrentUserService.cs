using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Mocks;

public class MockCurrentUserService : ICurrentUserService
{
    public long UserId => SeedConstants.AdminId;
    public Roles Role => Roles.Admin;
    public async Task<string> GetFullNameAsync(CancellationToken ct)
    {
        return await Task.FromResult("");
    }

    public bool IsStaffTeam => Role is Roles.Admin or Roles.Secretary;

    public long UserRoleId => SeedConstants.AdminUserRoleId;
}
