using Studio.Domain.Enums;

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
    ShortUrlPaymentTypes ShortUrlPaymentType = ShortUrlPaymentTypes.ProjectDebit,
    bool AcceptRulesBeforePay = false,
    bool SendRemindSms = false,
    string RemindDate = null,
    string RemindTime = null,
    string RemindNotifText = null,
    string ExpireDate = null,
    string ExpireTime = null,
    string ExpireNotifText = null,
    // Finance V3 «بابت» (stored with the link, applied when the gateway confirms). null = server default.
    Studio.Application.Features.Finance.Ledger.PaymentAllocationRequest Allocation = null
    ) : IRequest<Result>;