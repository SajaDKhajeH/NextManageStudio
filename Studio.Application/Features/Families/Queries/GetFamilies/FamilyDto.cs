namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class FamilyDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string MotherFullName { get; set; }
    public string FatherFullName { get; set; }
    public string MotherMobile { get; set; }
    public string FatherMobile { get; set; }
    public string CreationBy { get; set; }
    public string CreationTime { get; set; }
    public bool Active { get; set; }
}
