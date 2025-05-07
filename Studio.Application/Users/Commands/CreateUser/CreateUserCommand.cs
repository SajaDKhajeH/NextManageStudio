using Studio.Domain.Enums;

namespace Studio.Application.Users.Commands.CreateUser;

public record CreateUserCommand(
     string FirstName,
     string LastName,
     bool Active,
     Gender Gender,
     string Mobile,
     string TelNumber,
     string UserName,
     string Password,
     int? MaxDiscount,
     string Desc,
     string Address
    ) : IRequest<Result<Guid>>;
