using Studio.Domain.Events;

namespace Studio.Application.Features.Families.Events;

internal class FamilyRegisterEvent : IDomainEvent, INotification
{
    public string FamilyTitle { get; set; }
    public string FatherMobile { get; set; }
    public string MotherMobile { get; set; }
    public DateTime OccurredOn { get; private set; }

    public FamilyRegisterEvent()
    {
        OccurredOn = DateTime.UtcNow;
    }
}