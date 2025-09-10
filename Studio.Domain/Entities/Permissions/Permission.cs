namespace Studio.Domain.Entities.Permissions;

public class Permission : CreateableEntity
{
    public int TenantId { get; set; }
    public short PageId { get; set; }
    public Page Page { get; set; }
    public long UserRoleId { get; set; }
    public UserRole UserRole { get; set; }
}
