namespace Studio.Domain.Entities.Permissions;

public class Permission
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public Page Page { get; set; }
    public User User { get; set; }
    public long CreationBy { get; set; }
    public DateTime CreationTime { get; set; }
}
