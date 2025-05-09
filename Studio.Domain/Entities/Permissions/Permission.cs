namespace Studio.Domain.Entities.Permissions;

public class Permission
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public short PageId { get; set; }
    public Page Page { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; }
    public Guid CreationBy { get; set; }
    public DateTime CreationTime { get; set; }
}
