namespace Studio.Domain.Entities;

public class Child : BaseEntity
{
    public string FirstName { get; set; }
    /// <summary>Optional. When empty, documents use the father's last name as before.</summary>
    public string LastName { get; set; }
    public const int NameMaxLength = 59;
    public Gender Gender { get; set; }
    public string BirthDate { get; set; }
    public DateTime? BirthDateMiladi { get; set; }
    public long? HospitalId { get; set; }
    public Item Hospital { get; set; }
    public long FamilyId { get; set; }
    public Family Family { get; set; }
}
