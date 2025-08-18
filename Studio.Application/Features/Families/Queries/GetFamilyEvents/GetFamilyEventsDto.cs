namespace Studio.Application.Features.Families.Queries.GetFamilyEvents;

public class GetFamilyEventsDto
{
    public string Key { get; set; }
    public string BirthDate { get; set; }
    public string ChildName { get; set; }
    public string Desc { get; set; }
    public string FamilyTitle { get; set; }
    public Guid FatherId { get; set; }
    public string FatherName { get; set; }
    public string FatherMobile { get; set; }
    public Guid MotherId { get; set; }
    public string MotherName { get; set; }
    public string MotherMobile { get; set; }
}
