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

    public long UserId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null)
                return 0;

            var userIdClaim = user.FindFirst("UserId");
            return userIdClaim != null ? long.Parse(userIdClaim.Value) : 0;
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

    public long UserRoleId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null)
                return 0;

            var userRoleIdClaim = user.FindFirst("UserRoleId");
            return userRoleIdClaim != null ? long.Parse(userRoleIdClaim.Value) : 0;
        }
    }
}
