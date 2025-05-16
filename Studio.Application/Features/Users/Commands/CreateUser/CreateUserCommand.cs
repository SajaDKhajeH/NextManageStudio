using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Commands.CreateUser;

public record CreateUserCommand(
     byte RoleId,
     string FirstName,
     string LastName,
     bool Active,
     Gender Gender,
     string Mobile,
     string Phone,
     string UserName,
     string Password,
     int? MaxDiscount,
     string Desc,
     string Address
    ) : IRequest<Result<Guid>>;
