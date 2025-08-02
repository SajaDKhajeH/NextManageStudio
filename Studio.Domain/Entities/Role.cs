namespace Studio.Domain.Entities;

public class Role
{
    public byte Id { get; set; }
    public string Name { get; set; }
    public string Title { get; set; }
    public ICollection<UserRole> RoleUsers { get; set; }
}
