using Studio.Domain.Enums;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommand : IRequest<Result<Guid>>
{
    public string Title { get; set; }
    public string MarriageDate { get; set; }
    public string Phone { get; set; }
    public bool Active { get; set; }
    public string Address { get; set; }
    public string Desc { get; set; }
    public Guid? DiscoveryMethodId { get; set; }
    public PersonDto Father { get; set; }
    public PersonDto Mother { get; set; }
    public List<ChildDto> Children { get; set; }
}

public class PersonDto
{
    public Guid? Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Mobile { get; set; }
    public string BirthDate { get; set; }
    public Gender Gender { get; set; }
    public bool HasData()
    {
        if (!string.IsNullOrEmpty(FirstName))
            return true;
        if (!string.IsNullOrEmpty(LastName))
            return true;
        if (!string.IsNullOrEmpty(Mobile))
            return true;
        if (!string.IsNullOrEmpty(BirthDate))
            return true;
        return false;
    }
}
public record ChildDto(
        Guid? Id,
 string FirstName,
 Gender Gender,
 string BirthDate,
 Guid? HospitalId
);