using Studio.Application.Features.NotificationTemplates;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public class GetScheduleDepositStateQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetScheduleDepositStateQuery, Result<GetScheduleDepositStateDto>>
{
    public async Task<Result<GetScheduleDepositStateDto>> Handle(GetScheduleDepositStateQuery request,
        CancellationToken ct)
    {
        var transaction = await uow.Transactions
            .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
            .Where(x => x.ScheduleId == request.Id)
            .Select(x => new
            {
                x.CreationTime,
                Amount = x.BesPrice
            }).FirstOrDefaultAsync(ct);

        string reminderNotifText;
        string cancelNotifText;

        var rulesAccepted = await uow.ProjectAcceptedRules
            .Where(x => x.ScheduleId != null && x.ScheduleId == request.Id)
            .AnyAsync(ct);

        var projectTypeIds = await uow.GetProjectTypeIdsAsync(request.Id, null, ct);

        reminderNotifText = (await uow.NotificationTemplates
            .ResolveAsync(NotificationTemplateKeys.DepositPaymentReminder, projectTypeIds, onlyActive: true, ct))
            ?.TemplateText;

        cancelNotifText = (await uow.NotificationTemplates
            .ResolveAsync(NotificationTemplateKeys.DepositPaymentExpired, projectTypeIds, onlyActive: true, ct))
            ?.TemplateText;

        var result = new GetScheduleDepositStateDto()
        {
            ReminderNotifText = reminderNotifText,
            CancelNotifText = cancelNotifText
        };

        if (transaction != null)
        {
            result.SetTransaction
            (
                transaction.CreationTime.ToShamsi(),
                transaction.CreationTime.TimeOfDay.ToTime(),
                (long)transaction.Amount,
                rulesAccepted
            );

            return Result<GetScheduleDepositStateDto>.Ok(result);
        }

        var now = DateTime.Now;

        var shortUrl = await uow.ShortUrls
            .Include(x => x.CreatedBy)
            .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
            .Where(x => x.TypeEntityId == request.Id)
            .Where(x => x.IsActive)
            .Where(x => x.ExpiresAt != null && x.ExpiresAt > now)
            .OrderByDescending(x => x.CreationTime)
            .Select(x => new
            {
                x.CreationTime,
                CreatedBy = $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}"
            }).FirstOrDefaultAsync(ct);

        if (shortUrl != null)
        {
            result.SetSms
                (
                    shortUrl.CreationTime.ToShamsi(),
                    shortUrl.CreationTime.TimeOfDay.ToTime(),
                    shortUrl.CreatedBy,
                    rulesAccepted
                );

            return Result<GetScheduleDepositStateDto>.Ok(result);
        }
        return Result<GetScheduleDepositStateDto>.Ok(result);
    }
}