namespace Studio.Domain.Entities.Permissions;

public class Permission
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public short PageId { get; set; }
    public Page Page { get; set; }
    public Guid UserRoleId { get; set; }
    public UserRole UserRole { get; set; }
    public Guid CreationBy { get; set; }
    public DateTime CreationTime { get; set; }
}
