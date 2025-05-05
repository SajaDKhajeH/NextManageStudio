using Studio.Domain.Entities;

namespace Studio.Application.Users.Commands.CreateUser;

public class CreateUserCommandHandler(IStudioUnitOfWork applicationUnitOfWork)
    : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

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
            Desc = request.Desc,
            Mobile = request.Mobile,
            MaxPercentForSetDiscount = request.MaxDiscount,
            Tel = request.TelNumber,
            Roles = new List<Role>() { new Role { Id = request.Role } }
        };
        _uow.Users.Add(user);
        var res = await _uow.SaveChangesAsync(cancellationToken);
        if (!res.IsSuccess)
            return res.Failed<Guid>();
        return Result<Guid>.Success(user.Id);
    }
}