using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Dtos;
using Studio.Application.Features.Families;
using Studio.Application.Features.Notification;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.BackgroundServices.Notifications;

public sealed class BirthdaySmsSenderWorker : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<BirthdaySmsSenderWorker> _logger;
    private IFamilyEventsReader _reader;
    private INotificationTemplateRenderer _renderer;
    private ISmsSender _sms;
    private IStudioUnitOfWork _uow;
    private DateTime? skipDay = null;


    public BirthdaySmsSenderWorker(
        IServiceProvider sp,
        ILogger<BirthdaySmsSenderWorker> logger)
    {
        _sp = sp;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
 #if DEBUG
         return;
 #endif
        var delay = TimeSpan.FromHours(1);
        var consecutiveFailures = 0;
        await Task.Delay(delay, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!NotificationConfig.IsValidTimeForSendNotification())
                {
                    await Task.Delay(delay, stoppingToken);
                    continue;
                }

                if (skipDay.HasValue)
                {
                    if (skipDay.Value == DateTime.Now.Date)
                    {
                        await Task.Delay(delay, stoppingToken);
                        continue;
                    }
                }

                // INFRA-06: one instance per tick (overlapped recycling / second instance would send twice).
                await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(_sp, "birthday-sms", _logger, stoppingToken);
                if (instanceLock == null)
                {
                    await Task.Delay(delay, stoppingToken);
                    continue;
                }

                using var scope = _sp.CreateScope();
                _uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
                _sms = scope.ServiceProvider.GetRequiredService<ISmsSender>();
                _renderer = scope.ServiceProvider.GetRequiredService<INotificationTemplateRenderer>();
                _reader = scope.ServiceProvider.GetRequiredService<IFamilyEventsReader>();


                string[] birthDateKeys =
                {
                    NotificationTemplateKeys.MotherBirthDate,
                    NotificationTemplateKeys.FatherBirthDate
                };
                var templates = await _uow.NotificationTemplates
                   .IgnoreQueryFilters()
                   .Join(_uow.Tenants, n => n.TenantId, t => t.Id, (n, t) => new { N = n, T = t })
                   .Where(x => x.T.Active && x.N.Active && x.N.SendSms && x.N.Deleted == false &&
                            (
                                (x.N.Key == NotificationTemplateKeys.FatherBirthDate && x.N.SendToFather)
                                ||
                                (x.N.Key == NotificationTemplateKeys.MotherBirthDate && x.N.SendToMother)
                                ||
                                (NotificationTemplateKeys.Mahgard.All.Contains(x.N.Key) && (x.N.SendToMother || x.N.SendToFather))
                            )
                    )
                   .Select(x => new
                   {
                       x.N.Id,
                       x.N.TenantId,
                       x.N.TemplateText,
                       x.N.SendToFather,
                       x.N.SendToMother,
                       x.N.Key,
                   }).ToListAsync(stoppingToken);
                var today = DateTime.Now.Date;
                int totalCount = 0;
                foreach (var template in templates)
                {
                    if (template.SendToFather)
                    {
                        if (template.Key == NotificationTemplateKeys.FatherBirthDate)
                        {
                            #region SendToFather
                            var fathers = await _uow.Families.IgnoreQueryFilters().Where
                                (x =>
                                    x.TenantId == template.TenantId &&
                                    x.Deleted == false &&
                                    x.Active &&
                                    x.Deleted == false &&
                                    x.FatherId != null &&
                                    (x.Father!.Mobile ?? "") != "" &&
                                    x.Father.BirthDateMiladi!.Value.Month == today.Month &&
                                    x.Father.BirthDateMiladi!.Value.Day == today.Day
                                ).Select(x => new PersonForSendSMS
                                {
                                    Id = x.FatherId!.Value,
                                    FamilyTitle = x.Title,
                                    Mobile = x.Father.Mobile,
                                    TenantId = x.TenantId
                                }).ToListAsync(stoppingToken);
                            fathers = fathers.Where(x => x.Mobile.IsValidMobile()).ToList();
                            if (fathers.Any())
                                totalCount += await SendNotificationsAsync(template.Id, template.TemplateText, fathers, stoppingToken);
                            #endregion
                        }
                        else if (NotificationTemplateKeys.Mahgard.All.Contains(template.Key))
                        {
                            var events = await _reader.GetUpcomingEventsAsync(
                                            template.TenantId,
                                            today,
                                            today,
                                            stoppingToken);

                            events = events.Where(x => x.Key == template.Key).ToList();
                            var fathers = events
                                .Where(x => (x.FatherMobile ?? "") != "")
                                .Select(x => new PersonForSendSMS
                                {
                                    Id = x.FatherId,
                                    FamilyTitle = x.FamilyTitle,
                                    Mobile = x.FatherMobile,
                                    TenantId = template.TenantId
                                }).ToList();
                            fathers = fathers.Where(x => x.Mobile.IsValidMobile()).ToList();
                            if (fathers.Any())
                                totalCount += await SendNotificationsAsync(template.Id, template.TemplateText, fathers, stoppingToken);
                        }
                    }
                    if (template.SendToMother)
                    {
                        if (template.Key == NotificationTemplateKeys.MotherBirthDate)
                        {
                            #region SendToMother
                            var mothers = await _uow.Families.IgnoreQueryFilters().Where
                                (x =>
                                    x.TenantId == template.TenantId &&
                                    x.Deleted == false &&
                                    x.Active &&
                                    x.Deleted == false &&
                                    x.MotherId != null &&
                                    (x.Mother!.Mobile ?? "") != "" &&
                                    x.Mother.BirthDateMiladi!.Value.Month == today.Month &&
                                    x.Mother.BirthDateMiladi!.Value.Day == today.Day
                                ).Select(x => new PersonForSendSMS
                                {
                                    Id = x.MotherId!.Value,
                                    FamilyTitle = x.Title,
                                    Mobile = x.Mother.Mobile,
                                    TenantId = x.TenantId
                                }).ToListAsync(stoppingToken);
                            mothers = mothers.Where(x => x.Mobile.IsValidMobile()).ToList();
                            if (mothers.Any())
                                totalCount += await SendNotificationsAsync(template.Id, template.TemplateText, mothers, stoppingToken);
                            #endregion
                        }
                        else if (NotificationTemplateKeys.Mahgard.All.Contains(template.Key))
                        {
                            var events = await _reader.GetUpcomingEventsAsync(
                                            template.TenantId,
                                            today,
                                            today,
                                            stoppingToken);

                            events = events.Where(x => x.Key == template.Key).ToList();
                            var mothers = events
                                .Where(x => (x.MotherMobile ?? "") != "")
                                .Select(x => new PersonForSendSMS
                                {
                                    Id = x.MotherId,
                                    FamilyTitle = x.FamilyTitle,
                                    Mobile = x.MotherMobile,
                                    TenantId = template.TenantId
                                }).ToList();

                            mothers = mothers.Where(x => x.Mobile.IsValidMobile()).ToList();
                            if (mothers.Any())
                                totalCount += await SendNotificationsAsync(template.Id, template.TemplateText, mothers, stoppingToken);
                        }
                    }
                }

                if (totalCount == 0)
                {
                    skipDay = DateTime.Now.Date;
                }

                consecutiveFailures = 0;
                await Task.Delay(delay, stoppingToken);
                continue;

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // graceful shutdown
            }
            catch (Exception ex)
            {
                // INFRA-05: back off (5 min, 10, 20, … capped at the normal hourly delay) instead of retrying at once —
                // the loop used to spin during a DB outage or on a persistent bad row.
                consecutiveFailures++;
                var backoff = TimeSpan.FromMinutes(Math.Min(delay.TotalMinutes, 5 * Math.Pow(2, Math.Min(consecutiveFailures - 1, 10))));
                _logger.LogError(ex, "BirthdaySmsSenderWorker loop error ({Failures} in a row); retrying in {Backoff}",
                    consecutiveFailures, backoff);
                try
                {
                    await Task.Delay(backoff, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // graceful shutdown
                }
            }
        }
    }

    private async Task<int> SendNotificationsAsync(long templateId, string templateText, List<PersonForSendSMS> persons, CancellationToken ct)
    {
        int counter = 0;
        foreach (var person in persons)
        {
            // Runs outside any request (tenant scope 0): bypass the tenant filter and scope explicitly (SEC-DB01).
            // Soft-deleted notifications still count as sent, so a deleted log row never causes a second SMS.
            bool exists = await _uow.Notifications
                                .IgnoreQueryFilters()
                                .AnyAsync(x =>
                                 x.TenantId == person.TenantId &&
                                 x.PersonId == person.Id &&
                                 x.SendAt.Date == DateTime.Now.Date &&
                                 x.TemplateId != null &&
                                 x.TemplateId == templateId &&
                                 x.IsSms
                                , ct);
            if (exists)
            {
                continue;
            }
            var values = new Dictionary<NotificationPlaceholder, string>
            {
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle
            };

            var text = _renderer.Render(templateText, values);

            var notif = Notification.Public
            (
                tenantId: person.TenantId,
                mobile: person.Mobile,
                text: text,
                personId: person.Id,
                templateId: templateId,
                createdById: SeedConstants.AdminId
            );
            _uow.Notifications.Add(notif);


            var notifSaveRes = await _uow.SaveChangesAsync(ct);
            if (notifSaveRes.IsFailure)
                return 0;

            var sendSMSRes = await _sms.SendSmsAsync(person.TenantId, person.Mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }
            await _uow.SaveChangesAsync(default);//not cancelable

            counter++;
        }
        return counter;
    }
}