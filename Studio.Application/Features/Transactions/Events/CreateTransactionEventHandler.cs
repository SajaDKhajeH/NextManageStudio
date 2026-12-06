using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.Transactions.Events;

// Payment receipt is still a payment event. Schedule finalization is staged atomically with the deposit transition.
internal sealed class CreateTransactionEventHandler(
    ISmsSender smsSender, IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService, ICurrentUserService currentUserService)
    : INotificationHandler<CreateTransactionEvent>
{
    public async Task Handle(CreateTransactionEvent notification, CancellationToken ct)
    {
        var template = await uow.NotificationTemplates.Where(x => x.Key == PayUrl.PayResultKey).SingleOrDefaultAsync(ct);
        if (template?.Active != true || !template.SendSms)
            return;
        var text = PayUrl.GeneratePayResultText(template.TemplateText, notification.FamilyTitle,
            notification.Receiver, notification.Price, notification.Date, notification.Time);
        var recipients = ParentRecipientResolver.Resolve(
            template.SendToFather, template.SendToMother,
            new ParentRecipientResolver.Parent(notification.FatherId, notification.FatherMobile),
            new ParentRecipientResolver.Parent(notification.MotherId, notification.MotherMobile));
        foreach (var parent in recipients)
            await SendAsync(notification, parent.Mobile, parent.PersonId.Value, text, template.Id, ct);
    }

    private async Task SendAsync(CreateTransactionEvent source, string mobile, long personId, string text, long templateId, CancellationToken ct)
    {
        var notification = Domain.Entities.Notification.Full(currentTenantService.CurrentTenant.TenantId,
            mobile, text, personId, templateId,
            currentUserService.UserId > 0 ? currentUserService.UserId : SeedConstants.AdminId,
            source.ProjectId, null, source.InvoiceId, source.ScheduleId);
        uow.Notifications.Add(notification);
        if (!(await uow.SaveChangesAsync(ct)).Success)
            return;
        var sent = await smsSender.SendSmsAsync(notification.TenantId, mobile, text, ct);
        if (sent.Success)
            notification.SetSuccess(sent.Data.MessageId, sent.Data.Cost);
        else
            notification.SetFailed(sent.Message);
        await uow.SaveChangesAsync(ct);
    }
}
