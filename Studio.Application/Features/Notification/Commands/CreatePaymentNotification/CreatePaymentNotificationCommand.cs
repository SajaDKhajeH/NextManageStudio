namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public sealed record CreatePaymentNotificationCommand(
    long? FamilyId,
    long? InvoiceId,
    long? ProjectId,
    decimal Price,
    string Text) : IRequest<Result>;