namespace Studio.Domain.Entities;

public class Child : BaseEntity<Guid>
{
    public string FirstName { get; set; }
    public Gender Gender { get; set; }
    public string BirthDate { get; set; }
    public DateTime? BirthDateMiladi { get; set; }
    public Guid? HospitalId { get; set; }
    public Item Hospital { get; set; }
    public Guid FamilyId { get; set; }
    public Family Family { get; set; }
}
