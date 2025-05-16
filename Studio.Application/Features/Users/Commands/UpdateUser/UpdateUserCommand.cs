using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Commands.UpdateUser;

public record UpdateUserCommand(
 Guid Id,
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
