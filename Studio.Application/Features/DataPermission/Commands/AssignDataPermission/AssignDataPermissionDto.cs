namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public class AssignDataPermissionDto
{
    public long? Id { get; set; }
    public long RowId { get; set; }
    public bool CanView { get; set; }
    public decimal? DiscountPercent { get; set; }
}
