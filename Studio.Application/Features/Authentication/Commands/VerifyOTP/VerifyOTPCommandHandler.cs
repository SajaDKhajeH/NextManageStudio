using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Authentication.Commands.VerifyOTP;

public class VerifyOTPCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<VerifyOTPCommand, Result<LoginUserDto>>
{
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
            return Result<LoginUserDto>.Failed("شماره موبایل شما در سیستم ثبت نشده!");
        }

        var notification = await uow.Notifications
             .Where(x => x.PersonId == personId)
             .Where(x => x.OTPCode != null)
             .OrderByDescending(x => x.Id)
             .FirstOrDefaultAsync(ct);
        if (notification?.SentTime == null)
        {
            return Result<LoginUserDto>.Failed("رمزیکبار مصرف تاکنون برای شما ارسال نشده!");
        }
        if (notification.Canceled)
        {
            return Result<LoginUserDto>.Failed("رمزیکبار مصرف قبلاً استفاده شده!");
        }
        if ((DateTime.Now - notification.SentTime.Value).TotalSeconds > 120)
        {
            return Result<LoginUserDto>.Failed("رمزیکبار مصرف منقضی شده!");
        }
        if (notification.OTPCode.Value != request.Code)
        {
            return Result<LoginUserDto>.Failed("رمزیکبار مصرف وارد شده نامعتبر است!");
        }
        notification.Canceled = true;
        notification.CanceledById = personId;
        notification.CanceledTime = DateTime.Now;
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result<LoginUserDto>.Failed(result.Message);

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