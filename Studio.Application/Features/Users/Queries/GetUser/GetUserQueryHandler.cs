namespace Studio.Application.Features.Users.Queries.GetUser;

public class GetUserQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetUserQuery, Result<GetUserDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<GetUserDto>> Handle(GetUserQuery request,
                                         CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users
        .Where(x => x.Id == request.Id)
        .Select(x => new GetUserDto
        {
            Active = x.Active,
            Address = x.Address,
            Desc = x.Description,
            FirstName = x.FirstName,
            LastName = x.LastName,
            MaxDiscount = x.MaxDiscountPriceAllow,
            Mobile = x.Mobile,
            Password = x.Password,
            Phone = x.Phone,
            RoleId = x.Roles.Select(x => x.Id).First(),
            UserName = x.UserName,
            Gender = x.Gender
        }).FirstOrDefaultAsync(cancellationToken);
        if (user == null)
        {
            return Result<GetUserDto>.Failed("user not found!");
        }
        return Result<GetUserDto>.Ok(user);
    }
}