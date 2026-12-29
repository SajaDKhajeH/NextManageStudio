using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.VerifyOTP;

public class VerifyOTPCommandHandler(
    IStudioUnitOfWork uow, IOtpChallengeStore otpStore, ITokenIssuer tokenIssuer, ILoginAuditLogger auditLogger,
    ICustomerSessionStore sessions, IOptionsMonitor<CustomerSessionOptions> sessionOptions, TimeProvider timeProvider)
    : IRequestHandler<VerifyOTPCommand, Result<LoginUserDto>>
{
    /// <summary>
    /// The only failure answer (SEC-A05): unknown number, no code sent, used, expired, wrong or out of attempts all look
    /// the same, so verify cannot be used to tell which numbers are customers.
    /// </summary>
    internal const string InvalidCodeMessage = "رمز یکبار مصرف نامعتبر یا منقضی شده است. در صورت نیاز کد جدید درخواست کنید.";

    public async Task<Result<LoginUserDto>> Handle(VerifyOTPCommand request, CancellationToken ct)
    {
        // Same normalization and person resolution as SendCustomerOTP, so both always mean the same customer.
        var mobile = request.MobileNumber.NormalizeMobile();
        var customer = await CustomerByMobile.FindAsync(uow, mobile, ct);
        if (customer == null)
        {
            return await Audit(LoginOutcomes.UnknownUser, mobile, null, ct);
        }
        var tenantId = customer.TenantId;
        var personId = customer.PersonId;
        var fullName = customer.FullName;

        // SEC-A02: read-only lookup; every state change below is a single conditional UPDATE (IOtpChallengeStore),
        // so parallel guesses cannot exceed MaxVerifyAttempts and a code cannot be redeemed twice.
        var otp = await uow.Notifications
             .AsNoTracking()
             .Where(x => x.TenantId == tenantId && x.PersonId == personId && x.OTPCode != null)
             .OrderByDescending(x => x.Id)
             .Select(x => new { x.Id, x.SentTime, x.Canceled, x.OTPCode, x.OTPVerifyAttempts })
             .FirstOrDefaultAsync(ct);
        if (otp?.SentTime == null
            || otp.Canceled
            || (DateTime.Now - otp.SentTime.Value).TotalSeconds > OtpPolicy.LifetimeSeconds)
        {
            return await Audit(LoginOutcomes.InvalidOtp, mobile, personId, ct);
        }
        if (otp.OTPVerifyAttempts >= OtpPolicy.MaxVerifyAttempts
            || !await otpStore.TryRegisterAttemptAsync(tenantId, otp.Id, OtpPolicy.MaxVerifyAttempts, ct))
        {
            return await Audit(LoginOutcomes.InvalidOtp, mobile, personId, ct);
        }
        if (otp.OTPCode.Value != request.Code
            || !await otpStore.TryConsumeAsync(tenantId, otp.Id, personId, DateTime.Now, ct))
        {
            return await Audit(LoginOutcomes.InvalidOtp, mobile, personId, ct);
        }

        var loginUserDto = new LoginUserDto
        {
            Id = personId,
            UserName = "",
            FullName = fullName,
            Roles = new List<LoginUserRoleDto>()
                {
                    new LoginUserRoleDto
                    {
                        Id = 0,
                        Title = "مشتری",
                        Name = "Customer",
                        UserRoleId = 0
                    }
                }
        };
        // API-01: issued here, not in the controller (customers have exactly one role; roles are not returned).
        // The token names a server-side session, so signing out of the panel really ends it.
        var minutes = sessionOptions.CurrentValue.Minutes;
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var session = new CustomerSession
        {
            Sid = Guid.NewGuid(),
            PersonId = personId,
            Mobile = mobile,
            CreatedUtc = utcNow,
            ExpiresUtc = utcNow.AddMinutes(minutes)
        };
        await sessions.StartAsync(session, ct);
        loginUserDto.Token = tokenIssuer.IssueSessionToken(loginUserDto, loginUserDto.Roles[0], session.Sid, session.ExpiresUtc);
        loginUserDto.ExpiresInSeconds = minutes * 60;
        loginUserDto.Roles = null;
        await auditLogger.LogAsync(
            new LoginAuditEntry(LoginMethods.Otp, LoginOutcomes.Succeeded, mobile, personId), ct); // customers have no staff Role
        return Result<LoginUserDto>.Ok(loginUserDto);
    }

    /// <summary>Records a failed attempt (never throws); the caller still gets the one generic answer.</summary>
    private async Task<Result<LoginUserDto>> Audit(LoginOutcomes outcome, string mobile, long? personId, CancellationToken ct)
    {
        await auditLogger.LogAsync(new LoginAuditEntry(LoginMethods.Otp, outcome, mobile, personId), ct);
        return Result<LoginUserDto>.Invalid(InvalidCodeMessage);
    }
}