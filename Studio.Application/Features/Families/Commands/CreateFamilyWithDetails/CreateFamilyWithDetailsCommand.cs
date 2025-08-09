using Studio.Application.Features.Families.Commands.Shared;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommand : IFamilyUpsert, IRequest<Result<Guid>>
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