using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Authentication.TwoFactor;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Tenants.Commands.ResetTenantUserTwoFactor;

/// <summary>For a studio whose only Admin lost the phone. The <c>PlatformAdmin</c> policy is the authorization.</summary>
public sealed record ResetTenantUserTwoFactorCommand(int TenantId, long UserId) : IRequest<Result>;

public sealed class ResetTenantUserTwoFactorCommandHandler(
    IStudioUnitOfWork uow,
    TwoFactorService twoFactor,
    IUserSessionStore sessions,
    TimeProvider timeProvider,
    ILogger<ResetTenantUserTwoFactorCommandHandler> logger,
    ILoginAuditLogger audit)
    : IRequestHandler<ResetTenantUserTwoFactorCommand, Result>
{
    public async Task<Result> Handle(ResetTenantUserTwoFactorCommand request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result.NotFound("مشتری یافت نشد");

        uow.UseTenant(request.TenantId);
        if (!await uow.Users.AnyAsync(x => x.Id == request.UserId && x.TenantId == request.TenantId, ct))
            return Result.NotFound("این کاربر در مجموعه انتخاب‌شده یافت نشد");

        await twoFactor.StageRemoveAsync(request.UserId, ct);
        await sessions.StageRevokeAllAsync(request.UserId, null, SessionRevokeReasons.TwoFactorChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);

        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);

        logger.LogInformation("Two-factor of user {UserId} in tenant {TenantId} was reset by a platform admin",
            request.UserId, request.TenantId);
        // The platform account is not named: a studio's own log does not show who the platform admins are.
        await audit.LogEventAsync(new SecurityAuditEntry(
            SecurityEvents.TwoFactorResetByPlatform, request.UserId, TenantId: request.TenantId));
        return Result.Ok("ورود دومرحله‌ای این کاربر غیرفعال شد");
    }
}
