using Studio.Application.Common;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Users.Commands.CreateUser;

public class CreateUserCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<Guid>> Handle(CreateUserCommand request, CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Gender = request.Gender,
            UserName = request.UserName,
            Password = request.Password,
            Active = request.Active,
            Address = request.Address,
            Description = request.Desc,
            Mobile = request.Mobile,
            MaxDiscountPriceAllow = request.MaxDiscount,
            Phone = request.Phone
        };
        user.Roles = new List<Role>()
        {
            new Role { Id = request.RoleId }
        };
        _uow.Users.Add(user);
        var res = await _uow.SaveChangesAsync(cancellationToken);
        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(user.Id);
    }
}