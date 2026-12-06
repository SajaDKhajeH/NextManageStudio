using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Invoices.Events;

internal sealed class CreateOrUpdateInvoiceEventHandler : INotificationHandler<CreateOrUpdateInvoiceEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;

    public CreateOrUpdateInvoiceEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow, ICurrentTenantService currentTenantService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
    }

    public async Task Handle(CreateOrUpdateInvoiceEvent notification, CancellationToken ct)
    {
        var invoiceChangeNotify = await _uow.NotificationTemplates
            .Where(x => x.Key == InvoiceUrl.InvoiceUrlKey)
            .SingleAsync(ct);

        if (!invoiceChangeNotify.Active)
        {
            return;
        }

        string text = InvoiceUrl.GenerateText(
            invoiceChangeNotify.TemplateText,
            notification.FamilyTitle,
            notification.InvoiceUrl,
            notification.ModPrice,
            notification.SumDiscount,
            notification.SumPrice
        );

        if (invoiceChangeNotify.SendSms)
        {
            var recipients = ParentRecipientResolver.Resolve(
                invoiceChangeNotify.SendToFather, invoiceChangeNotify.SendToMother,
                new ParentRecipientResolver.Parent(notification.FatherId, notification.FatherMobile),
                new ParentRecipientResolver.Parent(notification.MotherId, notification.MotherMobile));
            foreach (var parent in recipients)
                await SendSmsAsync(parent.Mobile, parent.PersonId.Value, text, invoiceChangeNotify.Id, notification.InvoiceId, ct);
        }
    }
    private async Task SendSmsAsync(string mobile,
        long personId,
        string text,
        long templateId,
        long invoiceId,
        CancellationToken ct)
    {
        var notif = Domain.Entities.Notification.ForInvoice
        (
            tenantId: _currentTenantService.CurrentTenant.TenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            templateId: templateId,
            invoiceId: invoiceId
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