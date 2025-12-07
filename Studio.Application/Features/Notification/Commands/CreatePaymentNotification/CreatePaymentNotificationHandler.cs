using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Features.Families.Services;
using Studio.Domain.Entities.Projects;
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
            return Result<List<Result>>.Failed("شناسه خانواده ارسال نشده!");
        }

        var familyIds = new List<long>()
        {
            familyId
        };

        var tenantId = currentTenantService.CurrentTenant.TenantId;

        if (request.AcceptRulesBeforePay)
        {
            if ((request.ProjectId ?? 0) == 0)
            {
                return Result<List<Result>>.Failed("شناسه پروژه ارسال نشده!");
            }
            var projectTypeId = await uow.Projects
                .Where(x => x.Id == request.ProjectId)
                .Select(x => x.ProjectTypeId)
                .SingleOrDefaultAsync();

            if (projectTypeId == 0)
            {
                return Result<List<Result>>.Failed("شناسه پروژه نامعتبر است!");
            }

            var projectTypeRule = await uow.Items
                .Where(x => x.Id == projectTypeId)
                .Where(x => x.Active)
                .Select(x => new
                {
                    x.Id,
                    x.NotificationTemplateId,
                    x.Desc
                }).SingleOrDefaultAsync(ct);

            var hasRule = !string.IsNullOrEmpty(projectTypeRule?.Desc);

            if (!hasRule)
            {
                return Result<List<Result>>.Failed("برای این نوع پروژه قوانین فعالی وجود ندارد!");
            }
        }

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
            ProjectId = request.ProjectId,
            AcceptRulesBeforePay = request.AcceptRulesBeforePay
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

        var failures = res.Data.Where(x => x.IsFailure);
        if (failures.Any())
        {
            var errorText = string.Join(Environment.NewLine, failures.Select(x => x.Message));
            return Result<List<Result>>.Failed(errorText);
        }

        return Result<List<Result>>.Ok(failures.ToList());
    }
}