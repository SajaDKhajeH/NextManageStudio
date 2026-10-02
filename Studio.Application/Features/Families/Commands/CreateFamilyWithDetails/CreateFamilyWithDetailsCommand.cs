using Studio.Application.Features.Families.Commands.Shared;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommand : IFamilyUpsert, IRequest<Result<long>>
{
    public string Title { get; set; }
    public string MarriageDate { get; set; }
    public string Phone { get; set; }
    public bool Active { get; set; }
    public string Address { get; set; }
    public string Desc { get; set; }
    public long? DiscoveryMethodId { get; set; }
    public bool RequireSettlementForMediaApproval { get; set; }
    public bool IsFromFastRegister { get; set; }
    public List<long> TagIds { get; set; }
    public PersonDto Father { get; set; }
    public PersonDto Mother { get; set; }
    public List<ChildDto> Children { get; set; }
}