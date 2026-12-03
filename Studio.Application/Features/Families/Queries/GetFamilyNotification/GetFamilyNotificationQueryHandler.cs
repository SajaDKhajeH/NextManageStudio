using Studio.Application.Features.NotificationTemplates;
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
        // With a schedule, the photo topic's override applies (e.g. the deposit link text of BasicData).
        var notifySetting = request.ScheduleId is > 0
            ? await uow.ResolveScheduleNotificationTemplateAsync(request.NotificationKey, request.ScheduleId.Value, onlyActive: false, ct)
            : await uow.NotificationTemplates.AsNoTracking()
                .Where(x => x.Key == request.NotificationKey)
                .OrderBy(x => x.Priority).ThenBy(x => x.Id)
                .FirstOrDefaultAsync(ct);
        // Tenants created before the deposit templates were seeded still have only the legacy link template.
        if (notifySetting == null && request.NotificationKey == Domain.Enums.NotificationTemplateKeys.DepositPaymentReminder)
            notifySetting = await uow.NotificationTemplates.AsNoTracking()
                .Where(x => x.Key == Domain.NotifyHelper.PayUrl.SchedulePayUrlKey)
                .OrderBy(x => x.Priority).ThenBy(x => x.Id)
                .FirstOrDefaultAsync(ct);
        if (notifySetting == null)
            return Result<GetFamilyNotificationDto>.NotFound("قالب پیامک یافت نشد!");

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
