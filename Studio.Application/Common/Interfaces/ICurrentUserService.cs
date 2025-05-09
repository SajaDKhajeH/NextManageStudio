using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces
{
    public interface ICurrentUserService
    {
        Guid UserId { get; }
        Roles[] Roles { get; }
    }
}
