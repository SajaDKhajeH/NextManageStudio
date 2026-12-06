using Studio.Application.Features.Schedules.Notifications;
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
        // Appointment messages come only from the photo topic's settings (ProjectTypeNotificationTemplate).
        bool isActive;
        string text;
        if (request.ScheduleId is > 0 && ScheduleMessageCatalog.Find(request.NotificationKey) != null)
        {
            var setting = await uow.ResolveScheduleMessageAsync(request.NotificationKey, request.ScheduleId.Value, onlyActive: false, ct);
            if (setting == null)
                return Result<GetFamilyNotificationDto>.NotFound("نوبت یافت نشد!");
            (isActive, text) = (setting.Active, setting.TemplateText);
        }
        else
        {
            var global = await uow.NotificationTemplates.AsNoTracking()
                .Where(x => x.Key == request.NotificationKey)
                .OrderBy(x => x.Priority).ThenBy(x => x.Id)
                .FirstOrDefaultAsync(ct);
            if (global == null)
                return Result<GetFamilyNotificationDto>.NotFound("قالب پیامک یافت نشد!");
            (isActive, text) = (global.Active, global.TemplateText);
        }

        var family = await uow.Families
            .Where(x => x.Id == request.Id)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title
            }).SingleAsync(ct);

        data.IsNotificationActive = isActive;
        data.NotificationText = text;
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
