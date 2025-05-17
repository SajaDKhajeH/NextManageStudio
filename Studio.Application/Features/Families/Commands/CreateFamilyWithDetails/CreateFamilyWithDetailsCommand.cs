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

public record PersonDto(
    Guid? Id,
 string FirstName,
 string LastName,
 string Mobile,
 string BirthDate,
 Gender Gender
);

public record ChildDto(
        Guid? Id,
 string FirstName,
 Gender Gender,
 string BirthDate,
 Guid? HospitalId
);