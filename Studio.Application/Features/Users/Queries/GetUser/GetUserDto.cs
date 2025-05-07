using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Queries.GetUser;

public record GetUserDto(Guid Id, Gender Gender, string Email);
