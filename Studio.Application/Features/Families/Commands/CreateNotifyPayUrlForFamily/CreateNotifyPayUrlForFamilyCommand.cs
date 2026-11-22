namespace Studio.Application.Features.Families.Commands.CreateNotifyPayUrlForFamily;

public class CreateNotifyPayUrlForFamilyCommand : IRequest<Result>
{
    public long FamilyId { get; set; }
    public decimal Price { get; set; }
    public string NotifyText { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
}
