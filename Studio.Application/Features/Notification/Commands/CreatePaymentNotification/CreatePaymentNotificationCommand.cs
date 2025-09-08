namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public sealed record CreatePaymentNotificationCommand(
    long? FamilyId,
    long? InvoiceId,
    long? ProjectId,
    bool SendToFather,
    bool SendToMother,
    decimal Price,
    string Text) : IRequest<Result>;