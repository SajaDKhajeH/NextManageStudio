namespace Studio.Domain.Entities.Permissions;

public class DataPermission : BaseEntity<Guid>
{
    public Guid RowId { get; set; }
    public DataPermissionCategories Category { get; set; }
    public Guid UserRoleId { get; set; }
    public UserRole UserRole { get; set; }
    public bool CanView { get; set; }
    public bool CanGoNext { get; set; }
    public bool CanGoPre { get; set; }
}
