namespace Studio.Application.Features.Families.Queries.GetFamilyInfoForTrackingModal;

public class FamilyInfoForTrackingDto
{
    public string Title { get; set; }
    public string FatherFullName { get; set; }
    public string FatherPhone { get; set; }
    public string FatherBirthDate { get; set; }
    public string MotherFullName { get; set; }
    public string MotherPhone { get; set; }
    public string MotherBirthDate { get; set; }
    public string ChildrenNames { get; set; }
    public string AcquaintanceMethod { get; set; }
    public List<CustomerTagForTrackingDto> CustomerTags { get; set; } = new();
}

public class CustomerTagForTrackingDto
{
    public string Title { get; set; }
    public string GroupTitle { get; set; }
}
