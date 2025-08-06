using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.Seed;

namespace Studio.Infrastructure.Persistence.Mocks;

public class MockCurrentUserService : ICurrentUserService
{
    public Guid UserId => new Guid(SeedConstants.AdminId);

    public Roles[] Roles => [Domain.Enums.Roles.Admin];

    public Guid UserRoleId => new Guid(SeedConstants.AdminUserRoleId);
}
