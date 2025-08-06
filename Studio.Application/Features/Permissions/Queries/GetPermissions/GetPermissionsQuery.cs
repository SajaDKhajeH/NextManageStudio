namespace Studio.Application.Features.Permissions.Queries.GetPermissions;

public class GetPermissionsQuery : IRequest<List<PermissionsDto>>
{
    public Guid UserRoleId { get; set; }
}

