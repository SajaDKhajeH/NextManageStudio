namespace Studio.Domain.Entities.Permissions;

public class DataPermission : BaseEntity<long>
{
    public long RowId { get; set; }
    public DataPermissionCategories Category { get; set; }
    public long UserRoleId { get; set; }
    public UserRole UserRole { get; set; }
    public bool CanView { get; set; }
    public bool CanGoNext { get; set; }
    public bool CanGoPre { get; set; }
}
