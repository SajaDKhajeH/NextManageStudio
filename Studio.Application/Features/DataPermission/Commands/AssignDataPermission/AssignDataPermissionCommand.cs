namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionCommand : IRequest<Result>
{
    public Guid UserRoleId { get; set; }
    public Domain.Enums.DataPermissionCategories? Category { get; set; }
    public List<AssignDataPermissionDto> Data { get; set; }
}
