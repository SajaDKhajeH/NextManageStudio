using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common;

namespace Studio.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IServiceProvider _sp;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        IServiceProvider sp)
    {
        _httpContextAccessor = httpContextAccessor;
        _sp = sp;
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

    public Roles Role
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null)
                return Roles.Unknown;

            var userRoleClaim = user.FindFirst(ClaimTypes.Role)?.Value ?? "Unknown";
            return Enum.Parse<Roles>(userRoleClaim);
        }
    }

    public async Task<string> GetFullNameAsync(CancellationToken ct)
    {
        var userId = UserId;

        if (userId == 0)
            return string.Empty;

        using var scope = _sp.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();

        var fullName = await uow.Persons
            .Where(x => x.Id == userId)
            .Select(x => x.FirstName + " " + x.LastName)
            .SingleAsync(ct);

        return fullName;
    }

    public bool IsStaffTeam => Role is Roles.Admin or Roles.Secretary;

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