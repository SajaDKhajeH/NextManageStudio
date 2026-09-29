using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsers;

public record GetAllUsersDto(long Id, string Title, string RoleTitle);