using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Queries.GetFamily;

public class GetFamilyDto
{
    public PersonForFamilyDto Mother { get; set; }
    public PersonForFamilyDto Father { get; set; }
    public string Title { get; set; }
    public string Phone { get; set; }
    public string Address { get; set; }
    public bool Active { get; set; }
    public string Desc { get; set; }
    public string MarriageDate { get; set; }
    public Guid? DiscoveryMethodId { get; set; }
    public List<ChildForFamilyDto> Children { get; set; }
}
public record ChildForFamilyDto(Guid Id, string Name, string BirthDate, Gender Gender, Guid? HospitalId);
public record PersonForFamilyDto(Guid Id, string FirstName, string LastName, string Mobile, string BirthDate);