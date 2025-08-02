namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public record GetAllRolesQuery(Guid? UserId) : IRequest<List<GetAllRolesDto>>;