using Studio.Application.Common.Interfaces;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Events;

internal class FamilyRegisterEventHandler : INotificationHandler<FamilyRegisterEvent>
{
    private readonly ISmsSender _smsSender;
    private readonly IStudioUnitOfWork _uow;

    public FamilyRegisterEventHandler(ISmsSender smsSender, IStudioUnitOfWork uow)
    {
        _smsSender = smsSender;
        _uow = uow;
    }

    public async Task Handle(FamilyRegisterEvent notification, CancellationToken ct)
    {
        var welcomeNotif = await _uow.NotificationTemplates
            .Where(x => x.Key == Welcome.WelcomeFamilyAfterRegisterKey)
            .SingleAsync(ct);

        if (!welcomeNotif.Active)
        {
            return;
        }

        string text = Welcome.GenerateText(welcomeNotif.TemplateText, notification.FamilyTitle);

        if (welcomeNotif.SendSms)
        {
            if (welcomeNotif.SendToFather && notification.FatherMobile.IsValidMobile())
                await _smsSender.SendSmsAsync(notification.FatherMobile, text, ct);

            if (welcomeNotif.SendToMother && notification.MotherMobile.IsValidMobile())
                await _smsSender.SendSmsAsync(notification.MotherMobile, text, ct);
        }
    }
}
