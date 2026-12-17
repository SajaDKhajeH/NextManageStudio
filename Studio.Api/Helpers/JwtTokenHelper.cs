using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Shared.Constants;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Studio.Api.Helpers;

/// <summary>Issues access tokens. Stateless singleton; lifetime comes from <see cref="JwtOptions.ExpiryMinutes"/>.</summary>
public sealed class JwtTokenHelper(IOptions<JwtOptions> options, TimeProvider timeProvider, ICurrentTenantService tenantService)
    : ITokenIssuer
{
    private readonly JwtOptions _options = options.Value;
    private readonly SigningCredentials _signingCredentials = new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Value.Secret)),
        SecurityAlgorithms.HmacSha256);

    public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => GenerateToken(user, role);

    public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc)
        => Write(user, role, expiresUtc, new Claim(StudioClaimTypes.SessionId, sid.ToString("N")));

    public string IssueImpersonationToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc,
        string platformUserName, bool allowWrite)
    {
        List<Claim> claims =
        [
            new(StudioClaimTypes.SessionId, sid.ToString("N")),
            new(StudioClaimTypes.ImpersonatedBy, platformUserName)
        ];
        if (allowWrite)
            claims.Add(new Claim(StudioClaimTypes.ImpersonationWrite, "1"));
        return Write(user, role, expiresUtc, [.. claims]);
    }

    public string GenerateToken(LoginUserDto user, LoginUserRoleDto role)
        => Write(user, role, timeProvider.GetUtcNow().UtcDateTime.AddMinutes(_options.ExpiryMinutes),
            user.PlatformMfa ? [new Claim(StudioClaimTypes.PlatformMfa, "1")] : []);

    private string Write(LoginUserDto user, LoginUserRoleDto role, DateTime expiresUtc, params Claim[] extra)
    {
        var claims = new List<Claim>
        {
            new(StudioClaimTypes.UserId, user.Id.ToString()),
            new(ClaimTypes.Role, role.Name),
            new(StudioClaimTypes.UserRoleId, role.UserRoleId.ToString()),
            new(StudioClaimTypes.FullName, user.FullName ?? string.Empty),
            new(JwtRegisteredClaimNames.NameId, user.UserName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };
        claims.AddRange(extra);

        // Bind the token to the tenant it was issued for (MAJ-10): enforced by UserValidationMiddleware.
        if (tenantService.CurrentTenant is { TenantId: > 0 } tenant)
            claims.Add(new Claim(StudioClaimTypes.TenantId, tenant.TenantId.ToString()));

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresUtc,
            signingCredentials: _signingCredentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
