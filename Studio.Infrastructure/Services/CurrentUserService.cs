using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using System.Security.Claims;

namespace Studio.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null)
                return Guid.Empty;

            var userIdClaim = user.FindFirst("UserId");
            return userIdClaim != null ? Guid.Parse(userIdClaim.Value) : Guid.Empty;
        }
    }

    public Roles[] Roles
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null)
                return new Roles[] { Domain.Enums.Roles.Unknown };

            var userRoleClaims = user.FindAll(ClaimTypes.Role);
            return userRoleClaims.Select(x => Enum.Parse<Roles>(x.Value)).ToArray();
        }
    }

    public Guid UserRoleId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null)
                return Guid.Empty;

            var userRoleIdClaim = user.FindFirst("UserRoleId");
            return userRoleIdClaim != null ? Guid.Parse(userRoleIdClaim.Value) : Guid.Empty;
        }
    }
}
