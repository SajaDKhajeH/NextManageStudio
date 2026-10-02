using Studio.Domain.Enums;
using Studio.Domain.Events;

namespace Studio.Application.Features.Transactions.Events;

internal class CreateTransactionEvent : IDomainEvent, INotification
{
    public long? ProjectId { get; set; }
    public long? ScheduleId { get; set; }
    public long? InvoiceId { get; set; }
    public string PhotoTopicTitle { get; set; }
    public string FamilyTitle { get; set; }
    public long? FatherId { get; set; }
    public string FatherMobile { get; set; }
    public long? MotherId { get; set; }
    public string MotherMobile { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public string Price { get; set; }
    public string Receiver { get; set; }
    public PayRegards PayRegard { get; set; }
    public DateTime OccurredOn { get; private set; }

    public CreateTransactionEvent()
    {
        OccurredOn = DateTime.Now;
    }
}
