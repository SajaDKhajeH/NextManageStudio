using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
    Guid UserRoleId { get; }
    Roles[] Roles { get; }
}
