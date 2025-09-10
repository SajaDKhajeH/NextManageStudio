namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public record GetAllRolesQuery(long? UserId) : IRequest<List<GetAllRolesDto>>;