using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;
public class CreatePaymentNotificationHandler(
    ICurrentTenantService currentTenantService,
    IStudioUnitOfWork uow,
    ISendNotificationService sendNotificationService)
: IRequestHandler<CreatePaymentNotificationCommand, Result>
{

    public async Task<Result> Handle(CreatePaymentNotificationCommand request, CancellationToken ct)
    {
        var familyId = request.FamilyId ?? 0;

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
            .SingleOrDefaultAsync(ct)) == "1";

        var shortUrlPaymentInfo = new ShortUrlPaymentInfo
        {
            IsToman = isToman,
            FamilyId = familyId,
            InvoiceId = request.InvoiceId,
            Price = request.Price,
            ProjectId = request.ProjectId
        };


        var res = await sendNotificationService.SendAllAsync(
            familyIds.ToArray(),
            request.SendToMother,
            request.SendToFather,
            request.Text,
            request.Price,
            shortUrlPaymentInfo,
            ct);

        if (!res.Success)
            return Result<List<Result>>.Failed(res.Message);

        if (res.Data.Where(x => x.IsFailure).Any())
            return Result<List<Result>>.Failed(string.Join(Environment.NewLine, res.Data.Where(x => x.IsFailure).Select(x => x.Message)));

        return Result<List<Result>>.Ok(res.Data.Where(x => x.IsFailure).ToList());
    }
}