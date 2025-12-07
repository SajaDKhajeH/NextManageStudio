namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public sealed record CreatePaymentNotificationCommand(
    long? FamilyId,
    long? InvoiceId,
    long? ProjectId,
    long? ScheduleId,
    bool SendToFather,
    bool SendToMother,
    decimal Price,
    string Text,
    bool AcceptRulesBeforePay
    ) : IRequest<Result>;