using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;
using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Authentication.Impersonation;

/// <param name="UserRoleId">May be omitted for a user with one active role.</param>
/// <param name="PlatformUserName">Taken from the caller's token by the controller, never from the body.</param>
/// <param name="PlatformMfa">Taken from the caller's token by the controller, never from the body.</param>
public sealed record StartImpersonationCommand(
    int TenantId, long UserId, long? UserRoleId, string Reason, bool AllowWrite = false,
    string PlatformUserName = null, bool PlatformMfa = false)
    : IRequest<Result<ImpersonationLinkDto>>;

/// <summary><see cref="Url"/> carries the code in its fragment, so it reaches no server log.</summary>
public sealed record ImpersonationLinkDto(string Url, int ExpiresInSeconds);

public sealed class StartImpersonationCommandValidator : AbstractValidator<StartImpersonationCommand>
{
    public StartImpersonationCommandValidator()
    {
        RuleFor(x => x.TenantId).GreaterThan(0);
        RuleFor(x => x.UserId).GreaterThan(0);
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("دلیل ورود را بنویسید")
            .MaximumLength(ImpersonationGrant.ReasonMaxLength);
    }
}

public sealed class StartImpersonationCommandHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore sessions,
    IImpersonationStore grants,
    IClientInfoAccessor clientInfo,
    IOptionsMonitor<ImpersonationOptions> options,
    IOptionsMonitor<AuthSessionOptions> sessionOptions,
    IOptionsMonitor<PlatformOptions> platform,
    TimeProvider timeProvider,
    ILogger<StartImpersonationCommandHandler> logger)
    : IRequestHandler<StartImpersonationCommand, Result<ImpersonationLinkDto>>
{
    public async Task<Result<ImpersonationLinkDto>> Handle(StartImpersonationCommand request, CancellationToken ct)
    {
        var settings = options.CurrentValue;
        if (!settings.Enabled || !sessionOptions.CurrentValue.Enabled)
            return Result<ImpersonationLinkDto>.Forbidden("ورود به‌جای کاربر روی این سرور فعال نیست");

        var account = platform.CurrentValue.Find(request.PlatformUserName);
        if (account is null)
            return Result<ImpersonationLinkDto>.Forbidden("حساب مدیر سامانه معتبر نیست");

        if (settings.RequirePlatformTwoFactor && !request.PlatformMfa)
            return Result<ImpersonationLinkDto>.Forbidden(
                "برای این کار حساب مدیر سامانه باید ورود دومرحله‌ای داشته باشد. پس از تنظیم آن، دوباره وارد شوید.");

        var tenant = await uow.Tenants.AsNoTracking()
            .Where(x => x.Id == request.TenantId && x.Active)
            .Select(x => new { x.DomainName })
            .FirstOrDefaultAsync(ct);
        if (tenant is null)
            return Result<ImpersonationLinkDto>.NotFound("مشتری فعالی با این شناسه یافت نشد");

        var host = OriginHost.Normalize(tenant.DomainName);
        if (host is null || (!host.Contains('.') && !host.StartsWith("localhost", StringComparison.Ordinal)))
            return Result<ImpersonationLinkDto>.Invalid("دامنه‌ی این مشتری درست ثبت نشده است");

        // The request runs on the platform admin's own domain: switch to the chosen tenant.
        uow.UseTenant(request.TenantId);

        var user = await sessions.FindUserAsync(request.UserId, ct);
        if (user is null || string.IsNullOrWhiteSpace(user.UserName))
            return Result<ImpersonationLinkDto>.NotFound("کاربر فعالی با نام کاربری یافت نشد");

        var roles = user.Roles.Where(x => LoginRoles.CanOpen(x.Id)).ToList();
        var role = request.UserRoleId is { } wanted
            ? roles.FirstOrDefault(x => x.UserRoleId == wanted)
            : roles.Count == 1 ? roles[0] : null;
        if (role is null)
            return Result<ImpersonationLinkDto>.Invalid("سمت کاربر را انتخاب کنید");

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var code = SessionSecrets.New();
        var ip = clientInfo.IpAddress;
        grants.Add(new ImpersonationGrant
        {
            TenantId = request.TenantId,
            CodeHash = SessionSecrets.Hash(code),
            UserId = user.UserId,
            UserRoleId = role.UserRoleId,
            PlatformUserName = account.UserName,
            Reason = request.Reason.Trim(),
            AllowWrite = request.AllowWrite,
            Ip = ip is { Length: > UserSession.IpMaxLength } ? ip[..UserSession.IpMaxLength] : ip,
            CreatedUtc = now,
            CodeExpiresUtc = now.AddSeconds(settings.CodeSeconds)
        });

        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<ImpersonationLinkDto>.Failed(saved.Message);

        // Server log only: the studio is not told (see IMPERSONATION_PLAN.md).
        logger.LogInformation(
            "Impersonation requested by {ImpersonatedBy} for user {UserId} of tenant {TenantId}, write {AllowWrite}: {Reason}",
            account.UserName, user.UserId, request.TenantId, request.AllowWrite, request.Reason.Trim());

        return Result<ImpersonationLinkDto>.Ok(
            new ImpersonationLinkDto($"https://{host}/Login.aspx#impersonate={code}", settings.CodeSeconds));
    }
}
