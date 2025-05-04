using Studio.Domain.Enums;

namespace Studio.Application.Users.Queries.GetUser;

public record GetUserDto(Guid Id, Gender Gender, string Email);
