namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionDto
{
    public Guid? Id { get; set; }
    public Guid RowId { get; set; }
    public bool CanView { get; set; }
    public bool CanGoNext { get; set; }
    public bool CanGoPre { get; set; }
}
