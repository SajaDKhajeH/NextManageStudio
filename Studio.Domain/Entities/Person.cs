namespace Studio.Domain.Entities;

public class Person : BaseEntity<Guid>
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public Gender Gender { get; set; }
    public string BirthDate { get; set; }
    public DateTime? BirthDateMiladi { get; set; }
    public string Mobile { get; set; } = string.Empty;
}
