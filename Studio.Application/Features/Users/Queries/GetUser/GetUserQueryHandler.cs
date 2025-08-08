using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Users.Queries.GetUser;

public class GetUserQueryHandler(IStudioUnitOfWork uow,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetUserQuery, Result<GetUserDto>>
{
    public async Task<Result<GetUserDto>> Handle(GetUserQuery request,
                                         CancellationToken cancellationToken = default)
    {
        var adminRole = (short)Domain.Enums.Roles.Admin;
        var user = await uow.Users.Include(x => x.UserRoles)
        .Where(x => x.Id == request.Id)
        .Select(x => new GetUserDto
        {
            Id = x.Id,
            Active = x.Active,
            Address = x.Address,
            Desc = x.Description,
            FirstName = x.FirstName,
            LastName = x.LastName,
            MaxDiscount = x.MaxDiscountPriceAllow,
            Mobile = x.Mobile,
            Password = x.Password,
            Phone = x.Phone,
            IsAdmin = x.UserRoles.Any(y => y.RoleId == adminRole),
            UserName = x.UserName,
            Gender = x.Gender
        }).FirstOrDefaultAsync(cancellationToken);

        if (user == null)
        {
            return Result<GetUserDto>.Failed("کاربری با این شناسه یافت نشد!");
        }

        if (user.IsAdmin)
        {
            if (user.Id != currentUserService.UserId)
            {
                user.Password = "";
            }
        }

        return Result<GetUserDto>.Ok(user);
    }
}