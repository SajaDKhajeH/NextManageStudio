namespace Studio.Domain.Entities;

public class Child : BaseEntity<long>
{
    public string FirstName { get; set; }
    public Gender Gender { get; set; }
    public string BirthDate { get; set; }
    public DateTime? BirthDateMiladi { get; set; }
    public long? HospitalId { get; set; }
    public Item Hospital { get; set; }
    public long FamilyId { get; set; }
    public Family Family { get; set; }
}
