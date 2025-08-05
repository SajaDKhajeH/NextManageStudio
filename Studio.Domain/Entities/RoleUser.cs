namespace Studio.Domain.Entities;

public class UserRole : BaseEntity<Guid>
{
    public byte RoleId { get; set; }
    public Role Role { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; }
    public bool Active { get; set; }
}
