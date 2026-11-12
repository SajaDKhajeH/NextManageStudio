using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandHandler(
    IStudioUnitOfWork uow,
    IPasswordHasher passwordHasher,
    StaffManagement.IStaffManagementGuard guard)
: IRequestHandler<UpdateUserCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        // SEC-A03: your own profile may be edited; Admin and Secretary accounts only by an Admin.
        var allowed = await guard.CanManageUserAsync(request.Id, allowSelf: true, cancellationToken);
        if (!allowed.Success)
            return allowed.Failed<long>();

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

        var user = await uow.Users.SingleAsync(x => x.Id == request.Id, cancellationToken);
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Gender = request.Gender;
        user.UserName = request.UserName;
        // Empty password = keep the current one (passwords are never sent to clients, so forms cannot echo them back).
        if (!string.IsNullOrEmpty(request.Password))
            user.Password = passwordHasher.Hash(request.Password);
        user.Active = request.Active;
        user.Address = request.Address;
        user.Description = request.Desc;
        user.Mobile = request.Mobile;
        user.MaxDiscountPriceAllow = request.MaxDiscount;
        user.Phone = request.Phone;
        uow.Users.Update(user);
        var res = await uow.SaveChangesAsync(cancellationToken);
        if (!res.Success)
            return res.Failed<long>();

        return Result<long>.Ok(user.Id);
    }
}
