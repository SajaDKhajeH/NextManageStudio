using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;

/// <summary>
/// The caller is a platform account with no user row in any tenant, so the staff-management rules do not apply; the
/// endpoint's <c>PlatformAdmin</c> policy is the authorization.
/// </summary>
public class SetTenantUserPasswordCommandHandler(
    IStudioUnitOfWork uow,
    IPasswordHasher passwordHasher,
    ILogger<SetTenantUserPasswordCommandHandler> logger,
    IUserSessionStore sessions,
    TimeProvider timeProvider,
    ILoginAuditLogger audit)
    : IRequestHandler<SetTenantUserPasswordCommand, Result>
{
    public async Task<Result> Handle(SetTenantUserPasswordCommand request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result.NotFound("مشتری یافت نشد");

        uow.UseTenant(request.TenantId);

        var user = await uow.Users
            .SingleOrDefaultAsync(x => x.Id == request.UserId && x.TenantId == request.TenantId, ct);
        if (user == null)
            return Result.NotFound("این کاربر در مجموعه انتخاب‌شده یافت نشد");

        if (string.IsNullOrWhiteSpace(user.UserName))
            return Result.Invalid("این فرد نام کاربری ندارد و نمی‌تواند وارد سامانه شود");

        if (PasswordPolicy.Check(request.Password, user.UserName) is { } rejected)
            return Result.Invalid(rejected);

        user.Password = passwordHasher.Hash(request.Password);
        user.MustChangePassword = true;
        await sessions.StageRevokeAllAsync(user.Id, null, SessionRevokeReasons.PasswordChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);

        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);

        logger.LogInformation("Password of user {UserId} in tenant {TenantId} was set by a platform admin",
            request.UserId, request.TenantId);
        await audit.LogEventAsync(new SecurityAuditEntry(
            SecurityEvents.PasswordSetByPlatform, user.Id, TenantId: request.TenantId, Identifier: user.UserName));
        return Result.Ok("رمز عبور جدید ذخیره شد");
    }
}
