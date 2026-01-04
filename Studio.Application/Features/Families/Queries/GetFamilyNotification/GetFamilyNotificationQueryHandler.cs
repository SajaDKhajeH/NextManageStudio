using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Queries.GetFamilyNotification;

public class GetFamilyNotificationQueryHandler(
        IStudioUnitOfWork uow
    ) : IRequestHandler<GetFamilyNotificationQuery, Result<GetFamilyNotificationDto>>
{
    public async Task<Result<GetFamilyNotificationDto>> Handle(
        GetFamilyNotificationQuery request,
        CancellationToken ct)
    {
        var data = new GetFamilyNotificationDto();
        var notifySetting = await uow.NotificationTemplates
            .Where(x => x.Key == request.NotificationKey)
            .SingleAsync(ct);

        var family = await uow.Families
            .Where(x => x.Id == request.Id)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title
            }).SingleAsync(ct);

        data.IsNotificationActive = notifySetting.Active;
        data.NotificationText = notifySetting.TemplateText;
        if (family.FatherId.HasValue)
        {
            var father = await uow.Persons
                .Where(x => x.Id == family.FatherId.Value)
                .Select(x => new { x.FirstName, x.LastName, x.Mobile })
                .SingleAsync(ct);
            data.FatherName = $"{father.FirstName} {father.LastName}";
            data.FatherHasMobile = father.Mobile.IsValidMobile();
        }
        if (family.MotherId.HasValue)
        {
            var mother = await uow.Persons
                .Where(x => x.Id == family.MotherId.Value)
                .Select(x => new { x.FirstName, x.LastName, x.Mobile })
                .SingleAsync(ct);
            data.MotherName = $"{mother.FirstName} {mother.LastName}";
            data.MotherHasMobile = mother.Mobile.IsValidMobile();
        }

        return Result<GetFamilyNotificationDto>.Ok(data);
    }
}
