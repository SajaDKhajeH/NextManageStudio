using Studio.Application.Common.Interfaces;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Events;

internal sealed class FamilyRegisterEventHandler : INotificationHandler<FamilyRegisterEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;
    private readonly ICurrentTenantService _currentTenantService;

    public FamilyRegisterEventHandler(
        ISmsSender smsSender,
        IStudioUnitOfWork uow, 
        ICurrentTenantService currentTenantService)
    {
        _smsSender = smsSender;
        _uow = uow;
        _currentTenantService = currentTenantService;
    }

    public async Task Handle(FamilyRegisterEvent notification, CancellationToken ct)
    {
        var welcomeNotif = await _uow.NotificationTemplates
            .Where(x => x.Key == Welcome.WelcomeFamilyAfterRegisterKey)
            .FirstOrDefaultAsync(ct);

        // APP-204: a tenant without a welcome template simply gets no welcome SMS.
        if (welcomeNotif == null || !welcomeNotif.Active)
        {
            return;
        }

        string text = Welcome.GenerateText(welcomeNotif.TemplateText, notification.FamilyTitle);

        if (welcomeNotif.SendSms)
        {
            if (welcomeNotif.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
            {
                await SendSmsAsync(
                    notification.FatherMobile,
                    notification.FatherId.Value,
                    text,
                    welcomeNotif.Id,
                    ct);
            }


            if (welcomeNotif.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
                await SendSmsAsync(
                    notification.MotherMobile,
                    notification.MotherId.Value,
                    text,
                    welcomeNotif.Id,
                    ct);
        }
    }

    private async Task SendSmsAsync(
        string mobile,
        long personId,
        string text,
        long templateId,
        CancellationToken ct)
    {
        var notif = Domain.Entities.Notification.Public
        (
            tenantId: _currentTenantService.CurrentTenant.TenantId,
            mobile: mobile,
            text: text,
            personId: personId,
            templateId: templateId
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
