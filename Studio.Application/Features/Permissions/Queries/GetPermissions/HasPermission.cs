namespace Studio.Application.Features.Permissions.Queries.GetPermissions;

public class PermissionsDto
{
    public short Id { get; set; }
    public string Name { get; set; }
    public string Title { get; set; }
    public bool HasPermission { get; set; }
}
