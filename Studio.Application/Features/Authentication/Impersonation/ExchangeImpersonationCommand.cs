using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Authentication.Impersonation;

/// <summary>Sent by the studio's own login page; the single-use code is the credential.</summary>
public sealed record ExchangeImpersonationCommand(string Code) : IRequest<Result<ImpersonationSessionDto>>;

public sealed class ImpersonationSessionDto
{
    public string Token { get; set; }
    public string Role { get; set; }
    public string FullName { get; set; }
    public string UserName { get; set; }
    public string PlatformUserName { get; set; }
    public bool AllowWrite { get; set; }
    public int ExpiresInSeconds { get; set; }
}

public sealed class ExchangeImpersonationCommandHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore sessions,
    IImpersonationStore grants,
    ITokenIssuer tokenIssuer,
    IClientInfoAccessor clientInfo,
    IOptionsMonitor<ImpersonationOptions> options,
    IOptionsMonitor<AuthSessionOptions> sessionOptions,
    IOptionsMonitor<PlatformOptions> platform,
    TimeProvider timeProvider,
    ILogger<ExchangeImpersonationCommandHandler> logger)
    : IRequestHandler<ExchangeImpersonationCommand, Result<ImpersonationSessionDto>>
{
    private const string Refused = "این لینک معتبر نیست یا قبلاً استفاده شده است. از پنل مدیریت دوباره بسازید.";

    public async Task<Result<ImpersonationSessionDto>> Handle(ExchangeImpersonationCommand request, CancellationToken ct)
    {
        var settings = options.CurrentValue;
        if (!settings.Enabled || !sessionOptions.CurrentValue.Enabled || string.IsNullOrWhiteSpace(request.Code))
            return Result<ImpersonationSessionDto>.Unauthorized(Refused);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        // Tenant-filtered: a code opened on another studio's domain is simply not found.
        var grant = await grants.FindByCodeHashAsync(SessionSecrets.Hash(request.Code), ct);
        if (grant is null || grant.ConsumedUtc != null || grant.CodeExpiresUtc <= now
            || platform.CurrentValue.Find(grant.PlatformUserName) is null)
            return Result<ImpersonationSessionDto>.Unauthorized(Refused);

        var user = await sessions.FindUserAsync(grant.UserId, ct);
        var role = user?.Roles.FirstOrDefault(x => x.UserRoleId == grant.UserRoleId);
        if (role is null)
            return Result<ImpersonationSessionDto>.Unauthorized(Refused);

        var sid = Guid.NewGuid();
        if (!await grants.TryConsumeAsync(grant.Id, sid, now, ct))
            return Result<ImpersonationSessionDto>.Unauthorized(Refused);

        var expires = now.AddMinutes(settings.SessionMinutes);
        var ip = clientInfo.IpAddress;
        var agent = clientInfo.UserAgent;
        sessions.Add(new UserSession
        {
            Sid = sid,
            UserId = user.UserId,
            UserRoleId = role.UserRoleId,
            // No refresh token: hashes of values nobody is given.
            RefreshKeyHash = SessionSecrets.Hash(SessionSecrets.New()),
            RefreshTokenHash = SessionSecrets.Hash(SessionSecrets.New()),
            CreatedUtc = now,
            LastSeenUtc = now,
            IdleExpiresUtc = expires,
            AbsoluteExpiresUtc = expires,
            Ip = ip is { Length: > UserSession.IpMaxLength } ? ip[..UserSession.IpMaxLength] : ip,
            UserAgent = agent is { Length: > UserSession.UserAgentMaxLength } ? agent[..UserSession.UserAgentMaxLength] : agent,
            ImpersonatorUserName = grant.PlatformUserName
        });
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<ImpersonationSessionDto>.Failed(saved.Message);

        var loginUser = new Queries.Login.LoginUserDto
        {
            Id = user.UserId,
            UserName = user.UserName,
            FullName = user.FullName,
            Roles = [role]
        };

        logger.LogInformation("Impersonation started by {ImpersonatedBy}: user {UserId}, session {Sid}, write {AllowWrite}",
            grant.PlatformUserName, user.UserId, sid, grant.AllowWrite);

        return Result<ImpersonationSessionDto>.Ok(new ImpersonationSessionDto
        {
            Token = tokenIssuer.IssueImpersonationToken(loginUser, role, sid, expires, grant.PlatformUserName, grant.AllowWrite),
            Role = role.Name,
            FullName = user.FullName,
            UserName = user.UserName,
            PlatformUserName = grant.PlatformUserName,
            AllowWrite = grant.AllowWrite,
            ExpiresInSeconds = settings.SessionMinutes * 60
        });
    }
}
