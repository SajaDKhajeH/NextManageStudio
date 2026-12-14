namespace Studio.Domain.Entities;

public class Person : BaseEntity
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public Gender Gender { get; set; }
    public string BirthDate { get; set; }
    public DateTime? BirthDateMiladi { get; set; }
    public string Mobile { get; set; } = string.Empty;
    /// <summary>The person asked not to receive survey SMS. Always wins over the survey consent setting.</summary>
    public bool SurveyOptOut { get; set; }
    public override string ToString()
    {
        return $"{FirstName} {LastName}";
    }
}
