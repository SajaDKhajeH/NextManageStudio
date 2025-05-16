using Studio.Domain.Entities;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public class UpdateUserCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<UpdateUserCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<Guid>> Handle(UpdateUserCommand request, CancellationToken cancellationToken = default)
    {
        var role = await _uow.Roles.SingleAsync(x => x.Id == request.RoleId);
        var user = await _uow.Users.Include(x => x.Roles).SingleAsync(x => x.Id == request.Id);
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
        _uow.Users.Update(user);
        var res = await _uow.SaveChangesAsync(cancellationToken);
        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(user.Id);
    }
}
