namespace Studio.Domain.Entities;

public class UserRole : BaseEntity<long>
{
    public byte RoleId { get; set; }
    public Role Role { get; set; }
    public long UserId { get; set; }
    public User User { get; set; }
    public bool Active { get; set; }
}
