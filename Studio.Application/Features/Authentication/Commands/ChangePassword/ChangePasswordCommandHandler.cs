using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.Commands.ChangePassword;

public class ChangePasswordCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IPasswordHasher passwordHasher,
    IOptions<PasswordChangeOptions> options,
    IUserSessionStore sessions,
    TimeProvider timeProvider,
    ILoginAuditLogger audit,
    IOptions<DemoOptions> demo)
    : IRequestHandler<ChangePasswordCommand, Result>
{
    public async Task<Result> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        if (demo.Value.Enabled)
            return Result.Forbidden(DemoOptions.RefusedMessage);

        var userId = currentUserService.UserId;
        var user = await uow.Users
                .Where(x => x.Id == userId)
                .SingleOrDefaultAsync(ct);

        if (user == null)
            return Result.NotFound("کاربری با این شناسه یافت نشد!");

        if (!user.Active)
            return Result.Forbidden("حساب کاربری شما غیرفعال است!");

        // A stolen or unattended session must not be enough to take the account over (SEC-A08).
        if (!string.IsNullOrEmpty(request.CurrentPassword))
        {
            if (passwordHasher.Verify(user.Password, request.CurrentPassword) == PasswordVerificationOutcome.Failed)
                return Result.Invalid("رمز عبور فعلی نادرست است");
        }
        else if (options.Value.RequireCurrentPassword)
        {
            return Result.Invalid("رمز عبور فعلی را وارد کنید");
        }

        var rejected = PasswordPolicy.Check(request.Password, user.UserName);
        if (rejected != null)
            return Result.Invalid(rejected);

        if (passwordHasher.Verify(user.Password, request.Password) != PasswordVerificationOutcome.Failed)
            return Result.Invalid("کلمه عبور جاری شما همین است!");

        user.Password = passwordHasher.Hash(request.Password);
        user.MustChangePassword = false;
        // Every other browser is signed out; this one stays.
        await sessions.StageRevokeAllAsync(userId, currentUserService.SessionId, SessionRevokeReasons.PasswordChanged,
            timeProvider.GetUtcNow().UtcDateTime, ct);

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        await audit.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordChanged, userId, Identifier: user.UserName));
        return Result.Ok();
    }
}
