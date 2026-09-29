using Studio.Domain.Events;

namespace Studio.Application.Features.Invoices.Events;

internal class CreateOrUpdateInvoiceEvent : IDomainEvent, INotification
{
    public long InvoiceId { get; set; }
    public string FamilyTitle { get; set; }
    public long? FatherId { get; set; }
    public string FatherMobile { get; set; }
    public long? MotherId { get; set; }
    public string MotherMobile { get; set; }
    public string Date { get; set; }
    public string InvoiceUrl { get; set; }
    public string ModPrice { get; set; }
    public string SumDiscount { get; set; }
    public string SumPrice { get; set; }
    
    public bool IsCreate { get; set; }
    public DateTime OccurredOn { get; private set; }

    public CreateOrUpdateInvoiceEvent()
    {
        OccurredOn = DateTime.Now;
    }
}
