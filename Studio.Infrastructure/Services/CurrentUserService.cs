using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using System.Security.Claims;

namespace Studio.Infrastructure.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public long? UserId
        {
            get
            {
                var user = _httpContextAccessor.HttpContext?.User;
                if (user == null)
                    return null;

                var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
                return userIdClaim != null ? long.Parse(userIdClaim.Value) : null;
            }
        }
    }
}
