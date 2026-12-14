using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.NotificationTemplates;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public class GetScheduleDepositStateQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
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

        // A deposit paid by a cheque that later bounced is reversed by a negative credit: no net deposit means unpaid.
        if (transaction != null)
        {
            var netDeposit = await uow.Transactions
                .Where(x => x.PayRegard == PayRegards.ScheduleDeposit && x.ScheduleId == request.Id)
                .SumAsync(x => x.BesPrice, ct);
            if (netDeposit <= 0)
                transaction = null;
        }

        string reminderNotifText;
        string cancelNotifText;

        var rulesAccepted = await uow.ProjectAcceptedRules
            .Where(x => x.ScheduleId != null && x.ScheduleId == request.Id)
            .AnyAsync(ct);

        // Deposit follow-ups have no on/off switch: the photo topic's texts are always the popup defaults.
        var reminderTemplate = await uow.ResolveScheduleMessageAsync(
            NotificationTemplateKeys.DepositPaymentReminder, request.Id, onlyActive: false, ct);
        reminderNotifText = reminderTemplate?.TemplateText;

        var cancelTemplate = await uow.ResolveScheduleMessageAsync(
            NotificationTemplateKeys.DepositPaymentExpired, request.Id, onlyActive: false, ct);
        cancelNotifText = cancelTemplate?.TemplateText;

        var result = new GetScheduleDepositStateDto()
        {
            ReminderNotifText = reminderNotifText,
            CancelNotifText = cancelNotifText
        };

        var appointment = await uow.Schedules.AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new { x.Date, x.Time })
            .FirstOrDefaultAsync(ct);
        if (appointment != null)
        {
            var defaults = await StudioSettingsStore.DepositReminderDefaultsAsync(uow, tenantService.CurrentTenant.TenantId, ct);
            var studioNow = AlertTime.ToTehran(DateTime.UtcNow);
            result.SetReminderSuggestion(defaults.ReminderEnabled,
                DepositReminderSuggestion.Before(appointment.Date, appointment.Time, defaults.ReminderHoursBefore, studioNow),
                DepositReminderSuggestion.Before(appointment.Date, appointment.Time, defaults.CancelHoursBefore, studioNow));
        }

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