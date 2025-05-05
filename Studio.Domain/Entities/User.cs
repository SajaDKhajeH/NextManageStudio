namespace Studio.Domain.Entities;

public class User : BaseEntity
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public Gender Gender { get; set; }
    public string Mobile { get; set; } = string.Empty;
    public string Tel { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool Active { get; set; }
    public int? MaxPercentForSetDiscount { get; set; }
    public string Desc { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public ICollection<Role> Roles { get; set; }
}