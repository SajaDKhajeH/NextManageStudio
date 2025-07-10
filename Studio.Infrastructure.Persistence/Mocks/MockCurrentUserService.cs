using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Mocks;

public class MockCurrentUserService : ICurrentUserService
{
    public Guid UserId => new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF");

    public Roles[] Roles => [Domain.Enums.Roles.Admin];
}
