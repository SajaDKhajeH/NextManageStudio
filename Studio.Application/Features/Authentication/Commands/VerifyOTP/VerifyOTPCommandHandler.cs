using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication.Commands.VerifyOTP;

public class VerifyOTPCommandHandler(IStudioUnitOfWork uow, IOtpChallengeStore otpStore, ITokenIssuer tokenIssuer)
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
        var customer = await CustomerByMobile.FindAsync(uow, request.MobileNumber.NormalizeMobile(), ct);
        if (customer == null)
        {
            return Result<LoginUserDto>.Invalid(InvalidCodeMessage);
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
            return Result<LoginUserDto>.Invalid(InvalidCodeMessage);
        }
        if (otp.OTPVerifyAttempts >= OtpPolicy.MaxVerifyAttempts
            || !await otpStore.TryRegisterAttemptAsync(tenantId, otp.Id, OtpPolicy.MaxVerifyAttempts, ct))
        {
            return Result<LoginUserDto>.Invalid(InvalidCodeMessage);
        }
        if (otp.OTPCode.Value != request.Code
            || !await otpStore.TryConsumeAsync(tenantId, otp.Id, personId, DateTime.Now, ct))
        {
            return Result<LoginUserDto>.Invalid(InvalidCodeMessage);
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
        loginUserDto.Token = tokenIssuer.IssueToken(loginUserDto, loginUserDto.Roles[0]);
        loginUserDto.Roles = null;
        return Result<LoginUserDto>.Ok(loginUserDto);
    }
}