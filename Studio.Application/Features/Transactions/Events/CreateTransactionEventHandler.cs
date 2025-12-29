using Studio.Application.Common.Interfaces;
using Studio.Shared.Extentions;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Transactions.Events;

internal sealed class CreateTransactionEventHandler : INotificationHandler<CreateTransactionEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;

    public CreateTransactionEventHandler(
        ISmsSender smsSender,
        IStudioUnitOfWork uow,
        ICurrentTenantService currentTenantService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
    }

    public async Task Handle(CreateTransactionEvent notification, CancellationToken ct)
    {
        var createPaymentNotify = await _uow.NotificationTemplates
            .Where(x => x.Key == PayUrl.PayResultKey)
            .SingleOrDefaultAsync(ct);

        if (createPaymentNotify?.Active ?? false)
        {
            string text = PayUrl.GeneratePayResultText(
            createPaymentNotify.TemplateText,
            notification.FamilyTitle,
            notification.Receiver,
            notification.Price,
            notification.Date,
            notification.Time
        );

            if (createPaymentNotify.SendSms)
            {
                if (createPaymentNotify.SendToFather && notification.FatherId.HasValue &&
                    notification.FatherMobile.IsValidMobile())
                    await SendSmsAsync(notification.FatherMobile, notification.FatherId.Value, text, ct);

                if (createPaymentNotify.SendToMother && notification.MotherId.HasValue &&
                    notification.MotherMobile.IsValidMobile())
                    await SendSmsAsync(notification.FatherMobile, notification.MotherId.Value, text, ct);
            }
        }



        if (notification.PayRegard == Domain.Enums.PayRegards.ScheduleDeposit)
        {
            var scheduleFinalizedNotify = await _uow.NotificationTemplates
                .Where(x => x.Key == ScheduleReminder.ScheduleFinalizedKey)
                .SingleOrDefaultAsync(ct);

            if (scheduleFinalizedNotify?.Active ?? false)
            {
                string text = ScheduleReminder.GenerateText(
                scheduleFinalizedNotify.TemplateText,
                notification.FamilyTitle,
                notification.Date,
                notification.Time
            );

                if (scheduleFinalizedNotify.SendSms)
                {
                    if (scheduleFinalizedNotify.SendToFather && notification.FatherId.HasValue &&
                        notification.FatherMobile.IsValidMobile())
                        await SendSmsAsync(notification.FatherMobile, notification.FatherId.Value, text, ct);

                    if (scheduleFinalizedNotify.SendToMother && notification.MotherId.HasValue &&
                        notification.MotherMobile.IsValidMobile())
                        await SendSmsAsync(notification.FatherMobile, notification.MotherId.Value, text, ct);
                }
            }
        }
    }

    private async Task SendSmsAsync(string mobile, long personId, string text, CancellationToken ct)
    {
        var notif = new Domain.Entities.Notification
        {
            Text = text,
            Mobile = mobile,
            IsSms = true,
            SendAt = DateTime.Now,
            PersonId = personId,
            TenantId = _currentTenantService.CurrentTenant.TenantId,
        };
        _uow.Notifications.Add(notif);

        var notifSaveRes = await _uow.SaveChangesAsync(ct);
        if (notifSaveRes.Success)
        {
            var sendSMSRes = await _smsSender.SendSmsAsync(notif.TenantId, mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SentTime = DateTime.Now;
                notif.SuccessId = data.MessageId;
                notif.Cost = data.Cost;
            }
            else
            {
                notif.FailedTime = DateTime.Now;
                notif.FailedText = sendSMSRes.Message;
            }

            await _uow.SaveChangesAsync(ct);
        }
    }
}