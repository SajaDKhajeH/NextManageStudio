namespace Studio.Application.Features.Users.Queries.GetAllUsersWithRole;

public record GetAllUsersWithRoleDto(long Id, long UserId, string FullName, Role Role);
public record Role(long Id, string Title);