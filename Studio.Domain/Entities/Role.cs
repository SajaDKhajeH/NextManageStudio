namespace Studio.Domain.Entities;

public class Role
{
    public int Id { get; set; }
    public Guid UserId { get; set; }  
    public byte RoleId { get; set; }
}
