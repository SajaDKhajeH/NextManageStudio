using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Commands.VerifyOTP;

public class VerifyOTPCommandHandler(IStudioUnitOfWork uow, IOtpChallengeStore otpStore)
    : IRequestHandler<VerifyOTPCommand, Result<LoginUserDto>>
{
    private const string TooManyAttemptsMessage =
        "تعداد دفعات مجاز ورود رمز یکبار مصرف به پایان رسیده است. لطفاً کد جدید درخواست کنید.";

    public async Task<Result<LoginUserDto>> Handle(VerifyOTPCommand request, CancellationToken ct)
    {
        string fullName = "";
        var father = await uow.Families
                      .Include(x => x.Father)
                      .Where(x => x.Father.Mobile == request.MobileNumber)
                      .Select(x => new
                      {
                          x.FatherId,
                          x.TenantId,
                          x.Father.FirstName,
                          x.Father.LastName
                      }).FirstOrDefaultAsync(ct);

        int tenantId = 0;
        long personId = 0;
        if (father == null)
        {
            var mother = await uow.Families
                .Include(x => x.Mother)
                .Where(x => x.Mother.Mobile == request.MobileNumber)
                .Select(x => new
                {
                    x.MotherId,
                    x.TenantId,
                    x.Mother.FirstName,
                    x.Mother.LastName
                }).FirstOrDefaultAsync(ct);

            if (mother != null)
            {
                fullName = $"{mother.FirstName} {mother.LastName}";
                tenantId = mother.TenantId;
                personId = mother.MotherId ?? 0;
            }
        }
        else
        {
            fullName = $"{father.FirstName} {father.LastName}";
            tenantId = father.TenantId;
            personId = father.FatherId ?? 0;
        }

        if (tenantId == 0)
        {
            return Result<LoginUserDto>.Invalid("شماره موبایل شما در سیستم ثبت نشده!");
        }

        // SEC-A02: read-only lookup; every state change below is a single conditional UPDATE (IOtpChallengeStore),
        // so parallel guesses cannot exceed MaxVerifyAttempts and a code cannot be redeemed twice.
        var otp = await uow.Notifications
             .AsNoTracking()
             .Where(x => x.TenantId == tenantId && x.PersonId == personId && x.OTPCode != null)
             .OrderByDescending(x => x.Id)
             .Select(x => new { x.Id, x.SentTime, x.Canceled, x.OTPCode, x.OTPVerifyAttempts })
             .FirstOrDefaultAsync(ct);
        if (otp?.SentTime == null)
        {
            return Result<LoginUserDto>.Invalid("رمزیکبار مصرف تاکنون برای شما ارسال نشده!");
        }
        if (otp.Canceled)
        {
            return Result<LoginUserDto>.Invalid("رمزیکبار مصرف قبلاً استفاده شده!");
        }
        if ((DateTime.Now - otp.SentTime.Value).TotalSeconds > OtpPolicy.LifetimeSeconds)
        {
            return Result<LoginUserDto>.Invalid("رمزیکبار مصرف منقضی شده!");
        }
        if (otp.OTPVerifyAttempts >= OtpPolicy.MaxVerifyAttempts
            || !await otpStore.TryRegisterAttemptAsync(tenantId, otp.Id, OtpPolicy.MaxVerifyAttempts, ct))
        {
            return Result<LoginUserDto>.Invalid(TooManyAttemptsMessage);
        }
        if (otp.OTPCode.Value != request.Code)
        {
            return Result<LoginUserDto>.Invalid("رمزیکبار مصرف وارد شده نامعتبر است!");
        }
        if (!await otpStore.TryConsumeAsync(tenantId, otp.Id, personId, DateTime.Now, ct))
        {
            return Result<LoginUserDto>.Invalid("رمزیکبار مصرف قبلاً استفاده شده!");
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
        return Result<LoginUserDto>.Ok(loginUserDto);
    }
}