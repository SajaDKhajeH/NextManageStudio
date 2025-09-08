using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Application.Notifications.Placeholders;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
public class CreatePaymentNotificationHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    ISendNotificationService sendNotificationService,
    IShortUrlRepo shortUrlRepo)
: IRequestHandler<CreatePaymentNotificationCommand, Result>
{

    public async Task<Result> Handle(CreatePaymentNotificationCommand request, CancellationToken cancellationToken)
    {
        var familyId = request.FamilyId ?? 0;
        if (familyId == 0)
            familyId = 0;//get by oriject or invoice

        if (familyId == 0)
        {
            return Result<List<Result>>.Failed("اطلاعات خانواده یافت نشد!");
        }

        var familyIds = new List<long>()
        {
            familyId
        };

        var tenantId = currentTenantService.CurrentTenant.TenantId;

        bool isToman = (await uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(cancellationToken)) == "1";

        var shortUrlPaymentInfo = new ShortUrlPaymentInfo
        {
            IsToman = isToman,
            FamilyId = familyId,
            InvoiceId = request.InvoiceId,
            Price = request.Price,
            ProjectId = request.ProjectId
        };

        var url = await shortUrlRepo.GenerateUrlAsync(shortUrlPaymentInfo, cancellationToken);

        var keyWords = new Dictionary<NotificationPlaceholder, string>()
        {
            [NotificationPlaceholder.Url] = url,
            [NotificationPlaceholder.Price] = request.Price.ToString("#,#").ToPersianNumber()
        };

        var res = await sendNotificationService.SendAllAsync(
            familyIds.ToArray(),
            request.SendToMother,
            request.SendToFather,
            request.Text,
            keyWords,
            cancellationToken);

        if (!res.Success)
            return Result<List<Result>>.Failed(res.Message);

        return Result<List<Result>>.Ok(res.Data.Where(x => x.IsFailure).ToList());
    }
}