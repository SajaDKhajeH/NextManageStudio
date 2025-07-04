using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Products.Events;

internal class ProductCreatedEventHandler : INotificationHandler<ProductCreatedEvent>
{
    private readonly ISmsSender _smsSender;
    //private readonly IEmailSender _emailSender;

    public ProductCreatedEventHandler()
    {
        //_smsSender = smsSender;
        // _emailSender = emailSender;
    }

    public async Task Handle(ProductCreatedEvent notification, CancellationToken cancellationToken)
    {
        // Process SMS Notifications
        if (notification.NotificationMode.HasFlag(NotificationModes.SMS))
        {
            string smsMessage = $"Invoice {notification.ProductId} has been created for {notification.InvoiceAmount:C}.";
            await _smsSender.SendSmsAsync(notification.CustomerPhoneNumber, smsMessage);
        }

        //// Process Email Notifications
        //if (notification.NotificationMode.HasFlag(NotificationMode.Email))
        //{
        //    string subject = $"Invoice Created: {notification.InvoiceId}";
        //    string body = $"Dear Customer, your invoice {notification.InvoiceId} has been created for {notification.InvoiceAmount:C}.";
        //    await _emailSender.SendEmailAsync(notification.CustomerEmail, subject, body);
        //}
    }
}
