using Studio.Domain.Entities;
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
    public long? DiscoveryMethodId { get; set; }
    public bool RequireSettlementForMediaApproval { get; set; }
    public List<ChildForFamilyDto> Children { get; set; }
}
public record ChildForFamilyDto(long Id, string Name, string BirthDate, Gender Gender, long? HospitalId);
public record PersonForFamilyDto(long Id, string FirstName, string LastName, string Mobile, string BirthDate);