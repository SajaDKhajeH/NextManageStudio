using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Mocks;

public class MockCurrentUserService : ICurrentUserService
{
    public long UserId => SeedConstants.AdminId;

    public Roles[] Roles => [Domain.Enums.Roles.Admin];

    public long UserRoleId => SeedConstants.AdminUserRoleId;
}
