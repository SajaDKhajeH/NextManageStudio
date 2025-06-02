using Studio.Domain.Entities;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<UpdateUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateUserCommand request, CancellationToken cancellationToken = default)
    {
        var role = await uow.Roles.SingleOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken);
        if (role == null)
        {
            return Result<Guid>.Failed("نقش کاربر نامعتبر است!");
        }

        if (!string.IsNullOrEmpty(request.Mobile))
        {
            var isDuplicateMobile = await uow.Users
                .Where(x => x.Mobile == request.Mobile && x.Id != request.Id)
                .AnyAsync(cancellationToken);

            if (isDuplicateMobile)
            {
                return Result<Guid>.Failed("شماره موبایل برای شخصی دیگر در سیستم ذخیره شده!");
            }
        }

        if (!string.IsNullOrEmpty(request.UserName))
        {
            var isDuplicateUserName = await uow.Users
                .Where(x => x.UserName == request.UserName && x.Id != request.Id)
                .AnyAsync(cancellationToken);

            if (isDuplicateUserName)
            {
                return Result<Guid>.Failed("نام کاربری برای شخصی دیگر در سیستم ذخیره شده!");
            }
        }

        var user = await uow.Users.Include(x => x.Roles).SingleAsync(x => x.Id == request.Id, cancellationToken);
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.Gender = request.Gender;
        user.UserName = request.UserName;
        user.Password = request.Password;
        user.Active = request.Active;
        user.Address = request.Address;
        user.Description = request.Desc;
        user.Mobile = request.Mobile;
        user.MaxDiscountPriceAllow = request.MaxDiscount;
        user.Phone = request.Phone;
        user.Roles = new List<Role>()
        {
            role
        };
        uow.Users.Update(user);
        var res = await uow.SaveChangesAsync(cancellationToken);
        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(user.Id);
    }
}
