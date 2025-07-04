using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Domain.Events;

namespace Studio.Application.Features.Products.Events;

public class ProductCreatedEvent : IDomainEvent, INotification
{
    public Guid ProductId { get; set; }
    public string CustomerPhoneNumber { get; set; }
    public string CustomerEmail { get; set; }
    public decimal InvoiceAmount { get; set; }
    public NotificationModes NotificationMode { get; set; }

    public DateTime OccurredOn { get; private set; }

    public ProductCreatedEvent(Guid productId, string customerPhoneNumber, string customerEmail,
    decimal invoiceAmount, NotificationModes notificationMode)
    {
        ProductId = productId;
        CustomerPhoneNumber = customerPhoneNumber;
        CustomerEmail = customerEmail;
        InvoiceAmount = invoiceAmount;
        NotificationMode = notificationMode;
        OccurredOn = DateTime.UtcNow; // The time the event occurred
    }
}
