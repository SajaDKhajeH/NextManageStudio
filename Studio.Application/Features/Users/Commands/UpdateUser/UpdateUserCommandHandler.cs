using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandHandler(
    IStudioUnitOfWork uow,
    IPasswordHasher passwordHasher,
    StaffManagement.IStaffManagementGuard guard,
    ICurrentUserService currentUserService,
    IOptions<PasswordChangeOptions> passwordOptions,
    IUserSessionStore sessions,
    TimeProvider timeProvider,
    ILoginAuditLogger audit,
    IOptions<DemoOptions> demo)
: IRequestHandler<UpdateUserCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        // SEC-A03: your own profile may be edited; Admin and Secretary accounts only by an Admin.
        var allowed = await guard.CanManageUserAsync(request.Id, allowSelf: true, cancellationToken);
        if (!allowed.Success)
            return allowed.Failed<long>();

        // The demo's visitors share its accounts: nobody may lock the others out.
        if (demo.Value.Enabled && !string.IsNullOrEmpty(request.Password))
            return Result<long>.Forbidden(DemoOptions.RefusedMessage);

        // A support session never sets credentials: they would outlive it.
        if (currentUserService.ImpersonatorUserName != null && !string.IsNullOrEmpty(request.Password))
            return Result<long>.Forbidden("در نشست پشتیبانی نمی‌توان رمز عبور تعیین کرد");

        // Your own password needs the current one (SEC-A08), which only ChangePassword asks for.
        if (passwordOptions.Value.RequireCurrentPassword && !string.IsNullOrEmpty(request.Password)
            && request.Id == currentUserService.UserId)
            return Result<long>.Invalid("برای تغییر رمز خودتان از «امنیت حساب» در منوی حساب استفاده کنید");

        if (!string.IsNullOrEmpty(request.Password)
            && PasswordPolicy.Check(request.Password, request.UserName) is { } rejected)
            return Result<long>.Invalid(rejected);

        if (!request.Active && await uow.Users.AnyAsync(x => x.Id == request.Id && x.Active, cancellationToken))
        {
            // Deactivation: never yourself, never the last active Admin.
            var removal = await guard.CanRemoveUserAsync(request.Id, cancellationToken);
            if (!removal.Success)
                return removal.Failed<long>();
        }

        if (!string.IsNullOrEmpty(request.Mobile))
        {
            var isDuplicateMobile = await uow.Users
                .Where(x => x.Mobile == request.Mobile && x.Id != request.Id)
                .AnyAsync(cancellationToken);

            if (isDuplicateMobile)
            {
                return Result<long>.Failed("شماره موبایل برای شخصی دیگر در سیستم ذخیره شده!");
            }
        }

        if (!string.IsNullOrEmpty(request.UserName))
        {
            var isDuplicateUserName = await uow.Users
                .Where(x => x.UserName == request.UserName && x.Id != request.Id)
                .AnyAsync(cancellationToken);

            if (isDuplicateUserName)
            {
                return Result<long>.Failed("نام کاربری برای شخصی دیگر در سیستم ذخیره شده!");
            }
        }

        var user = await uow.Users.FindAsync(request.Id, cancellationToken);
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Gender = request.Gender;
        user.UserName = request.UserName;
        // Empty password = keep the current one (passwords are never sent to clients, so forms cannot echo them back).
        if (!string.IsNullOrEmpty(request.Password))
        {
            user.Password = passwordHasher.Hash(request.Password);
            user.MustChangePassword = request.Id != currentUserService.UserId;
        }
        user.Active = request.Active;
        user.Address = request.Address;
        user.Description = request.Desc;
        user.Mobile = request.Mobile;
        user.MaxDiscountPriceAllow = request.MaxDiscount;
        user.Phone = request.Phone;

        // A new password ends the other sign-ins; deactivation ends them all, so reactivating does not revive one.
        if (!request.Active || !string.IsNullOrEmpty(request.Password))
        {
            var keep = request.Active && request.Id == currentUserService.UserId ? currentUserService.SessionId : null;
            await sessions.StageRevokeAllAsync(request.Id, keep,
                request.Active ? SessionRevokeReasons.PasswordChanged : SessionRevokeReasons.Deactivated,
                timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        }

        var res = await uow.SaveChangesAsync(cancellationToken);
        if (!res.Success)
            return res.Failed<long>();

        if (!string.IsNullOrEmpty(request.Password))
            await audit.LogEventAsync(request.Id == currentUserService.UserId
                ? new SecurityAuditEntry(SecurityEvents.PasswordChanged, request.Id, Identifier: request.UserName)
                : new SecurityAuditEntry(SecurityEvents.PasswordSetByAdmin, request.Id, currentUserService.UserId,
                    Identifier: request.UserName));

        return Result<long>.Ok(user.Id);
    }
}
