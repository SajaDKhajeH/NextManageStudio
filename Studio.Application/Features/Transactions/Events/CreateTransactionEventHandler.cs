using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.NotificationTemplates;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Events;

internal sealed class CreateTransactionEventHandler : INotificationHandler<CreateTransactionEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;
    private readonly ICurrentUserService _currentUserService;

    public CreateTransactionEventHandler(
        ISmsSender smsSender,
        IStudioUnitOfWork uow,
        ICurrentTenantService currentTenantService,
        ICurrentUserService currentUserService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
        _currentUserService = currentUserService;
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
                if (createPaymentNotify.SendToFather &&
                    notification.FatherId.HasValue &&
                    notification.FatherMobile.IsValidMobile())
                {
                    await SendSmsAsync(
                        notification.FatherMobile,
                        notification.FatherId.Value,
                        text,
                        createPaymentNotify.Id,
                        notification.ProjectId,
                        notification.InvoiceId,
                        notification.ScheduleId,
                        ct);
                }


                if (createPaymentNotify.SendToMother &&
                    notification.MotherId.HasValue &&
                    notification.MotherMobile.IsValidMobile())
                {
                    await SendSmsAsync(
                        notification.MotherMobile,
                        notification.MotherId.Value,
                        text,
                        createPaymentNotify.Id,
                        notification.ProjectId,
                        notification.InvoiceId,
                        notification.ScheduleId,
                        ct);
                }
            }
        }

        if (notification.PayRegard == Domain.Enums.PayRegards.ScheduleDeposit)
        {
            var projectTypeIds = await _uow.GetProjectTypeIdsAsync(notification.ScheduleId, notification.ProjectId, ct);
            var scheduleFinalizedNotify = await _uow.NotificationTemplates
                .ResolveAsync(ScheduleReminder.ScheduleFinalizedKey, projectTypeIds, onlyActive: false, ct);

            if (scheduleFinalizedNotify?.Active ?? false)
            {
                string text = ScheduleReminder.GenerateText(
                scheduleFinalizedNotify.TemplateText,
                notification.PhotoTopicTitle,
                notification.FamilyTitle,
                notification.Date,
                notification.Time
            );

                if (scheduleFinalizedNotify.SendSms)
                {
                    if (scheduleFinalizedNotify.SendToFather &&
                        notification.FatherId.HasValue &&
                        notification.FatherMobile.IsValidMobile())
                    {
                        await SendSmsAsync(
                            notification.FatherMobile,
                            notification.FatherId.Value,
                            text,
                            scheduleFinalizedNotify.Id,
                            notification.ProjectId,
                            notification.InvoiceId,
                            notification.ScheduleId,
                            ct);
                    }

                    if (scheduleFinalizedNotify.SendToMother &&
                        notification.MotherId.HasValue &&
                        notification.MotherMobile.IsValidMobile())
                    {
                        await SendSmsAsync(
                            notification.MotherMobile,
                            notification.MotherId.Value,
                            text,
                            scheduleFinalizedNotify.Id,
                            notification.ProjectId,
                            notification.InvoiceId,
                            notification.ScheduleId,
                            ct);
                    }
                }
            }
        }
    }

    private async Task SendSmsAsync(
        string mobile,
        long personId,
        string text,
        long templateId,
        long? projectId,
        long? invoiceId,
        long? scheduleId,
        CancellationToken ct)
    {
        var notif = Domain.Entities.Notification.Full
        (
            tenantId: _currentTenantService.CurrentTenant.TenantId,
                mobile: mobile,
                text: text,
                personId: personId,
                templateId: templateId,
                createdById: (_currentUserService?.UserId ?? 0) > 0 ? _currentUserService.UserId : SeedConstants.AdminId,
                projectId: projectId,
                notificationScheduleId: null,
                invoiceId: invoiceId,
                scheduleId: scheduleId
        );
        _uow.Notifications.Add(notif);

        var notifSaveRes = await _uow.SaveChangesAsync(ct);
        if (notifSaveRes.Success)
        {
            var sendSMSRes = await _smsSender.SendSmsAsync(notif.TenantId, mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }

            await _uow.SaveChangesAsync(ct);
        }
    }
}