namespace Studio.Application.Features.Permissions.Queries.GetPermissions;

public class GetPermissionsQuery : IRequest<List<PermissionsDto>>
{
    public Guid UserId { get; set; }
}

