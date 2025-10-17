using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Dtos;
using Studio.Application.Features.Notification;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.BackgroundServices.Notifications;

public sealed class MinutelySmsSenderWorker : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<BirthdaySmsSenderWorker> _logger;
    private INotificationTemplateRenderer _renderer;
    private ISmsSender _sms;
    private IStudioUnitOfWork _uow;


    public MinutelySmsSenderWorker(
        IServiceProvider sp,
        ILogger<BirthdaySmsSenderWorker> logger)
    {
        _sp = sp;
        _logger = logger;
    }
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        //TODO:: Be 60
        var delay = TimeSpan.FromSeconds(6);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(delay, ct);

                if (!NotificationConfig.IsValidTimeForSendNotification())
                {
                    await Task.Delay(delay, ct);
                    continue;
                }


                using var scope = _sp.CreateScope();
                _uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
                _sms = scope.ServiceProvider.GetRequiredService<ISmsSender>();
                _renderer = scope.ServiceProvider.GetRequiredService<INotificationTemplateRenderer>();

                var now = DateTime.UtcNow;

                var due = await _uow.NotificationSchedules
                            .IgnoreQueryFilters()
                            .Join(_uow.Tenants, n => n.TenantId, t => t.Id, (n, t) => new { N = n, T = t })
                            .Where(x =>
                                x.T.Active &&
                                x.N.Deleted == false &&
                                x.N.SentAt == null &&
                                x.N.SendAt <= now)
                            .OrderBy(x => x.N.SendAt)
                            .Select(x => x.N)
                            .Take(100)
                            .ToListAsync(ct);

                if (!due.Any())
                {
                    continue;
                }

                var tenantIds = due.Select(x => x.TenantId).ToList();

                var templates = await _uow.NotificationTemplates
                   .IgnoreQueryFilters()
                   .Where
                   (x => tenantIds.Contains(x.TenantId) && x.Active && x.SendSms && x.Deleted == false &&
                        (
                            (
                                x.Key == NotificationTemplateKeys.ScheduleReminder && (x.SendToFather || x.SendToMother)
                            ) ||
                            (
                                x.Key == NotificationTemplateKeys.InvoiceUrl && (x.SendToFather || x.SendToMother)
                            )
                        )
                    )
                   .Select(x => new
                   {
                       x.Id,
                       x.TenantId,
                       x.TemplateText,
                       x.SendToFather,
                       x.SendToMother,
                       x.Key
                   }).ToListAsync(ct);

                foreach (var n in due)
                {
                    foreach (var template in templates.Where(x => x.TenantId == n.TenantId))
                    {
                        if (n.EntityName == nameof(Schedule) && template.Key == NotificationTemplateKeys.ScheduleReminder)
                        {
                            var schedule = await _uow.Schedules
                                .IgnoreQueryFilters()
                                .Include(x => x.Family)
                                .SingleOrDefaultAsync(x => x.Id == n.EntityId, ct);
                            if (schedule == null || schedule.Deleted || schedule.IsCanceled)
                            {
                                await SetSentAsync(n, ct);
                                continue;
                            }

                            var fatherId = schedule.Family.FatherId;

                            if (template.SendToFather && fatherId.HasValue)
                            {
                                var father = await _uow.Families
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == schedule.Family.Id && x.FatherId != null)
                                    .Select(x => new PersonForSendSMS
                                    {
                                        Id = x.FatherId!.Value,
                                        FamilyTitle = x.Title,
                                        Mobile = x.Father.Mobile,
                                        TenantId = x.TenantId
                                    }).SingleOrDefaultAsync(ct);

                                if (father != null)
                                {
                                    if (father.Mobile.IsValidMobile())
                                    {
                                        await SendNotificationsAsync(template.Id, template.TemplateText, ct, father);
                                    }
                                }
                            }

                            var motherId = schedule.Family.MotherId;

                            if (template.SendToMother && motherId.HasValue)
                            {
                                var mother = await _uow.Families
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == schedule.Family.Id && x.MotherId != null)
                                    .Select(x => new PersonForSendSMS
                                    {
                                        Id = x.MotherId!.Value,
                                        FamilyTitle = x.Title,
                                        Mobile = x.Mother!.Mobile,
                                        TenantId = x.TenantId
                                    }).SingleOrDefaultAsync(ct);

                                if (mother != null)
                                {
                                    if (mother.Mobile.IsValidMobile())
                                    {
                                        await SendNotificationsAsync(template.Id, template.TemplateText, ct, mother);
                                    }
                                }
                            }

                            await SetSentAsync(n, ct);
                        }
                        else if (n.EntityName == nameof(Invoice) && template.Key == NotificationTemplateKeys.InvoiceUrl)
                        {
                            var invoice = await _uow.Invoices.SingleOrDefaultAsync(x => x.Id == n.EntityId, ct);

                            if (invoice == null || invoice.Deleted)
                            {
                                await SetSentAsync(n, ct);
                                continue;
                            }

                            var fatherId = invoice.Family.FatherId;

                            if (template.SendToFather && fatherId.HasValue)
                            {
                                var father = await _uow.Families
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == invoice.Family.Id && x.FatherId != null)
                                    .Select(x => new PersonForSendSMS
                                    {
                                        Id = x.FatherId!.Value,
                                        FamilyTitle = x.Title,
                                        Mobile = x.Father.Mobile,
                                        TenantId = x.TenantId
                                    }).SingleOrDefaultAsync(ct);

                                if (father != null)
                                {
                                    if (father.Mobile.IsValidMobile())
                                    {
                                        await SendNotificationsAsync(template.Id, template.TemplateText, ct, father);
                                    }
                                }
                            }

                            var motherId = invoice.Family.MotherId;

                            if (template.SendToMother && motherId.HasValue)
                            {
                                var mother = await _uow.Families
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == invoice.Family.Id && x.MotherId != null)
                                    .Select(x => new PersonForSendSMS
                                    {
                                        Id = x.MotherId!.Value,
                                        FamilyTitle = x.Title,
                                        Mobile = x.Mother!.Mobile,
                                        TenantId = x.TenantId
                                    }).SingleOrDefaultAsync(ct);

                                if (mother != null)
                                {
                                    if (mother.Mobile.IsValidMobile())
                                    {
                                        await SendNotificationsAsync(template.Id, template.TemplateText, ct, mother);
                                    }
                                }
                            }

                            await SetSentAsync(n, ct);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // graceful shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MinutelySmsSenderWorker loop error.");
            }
        }
    }

    private async Task SetSentAsync(NotificationSchedule n, CancellationToken ct)
    {
        n.SentAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync(ct);
    }

    private async Task<int> SendNotificationsAsync(long templateId, string templateText, CancellationToken ct, params PersonForSendSMS[] persons)
    {
        int counter = 0;
        foreach (var person in persons)
        {
            bool exists = await _uow.Notifications
                                .AnyAsync(x =>
                                 x.PersonId == person.Id &&//this is unique for add tenants then not need check tenant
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

            var notif = new Notification
            {
                Text = text,
                Mobile = person.Mobile,
                IsSms = true,
                SendAt = DateTime.Now,
                PersonId = person.Id,
                TemplateId = templateId,
                TenantId = person.TenantId,
                CreatedById = SeedConstants.AdminId
            };
            _uow.Notifications.Add(notif);


            var notifSaveRes = await _uow.SaveChangesAsync(ct);
            if (notifSaveRes.IsFailure)
                return 0;

            var sendSMSRes = await _sms.SendSmsAsync(person.Mobile, text, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SentTime = DateTime.Now;
                notif.SuccessId = data.MessageId;
                notif.Cost = data.Cost;
            }
            else
            {
                notif.FailedTime = DateTime.Now;
                notif.FailedText = sendSMSRes.Message;
            }
            await _uow.SaveChangesAsync(default);//not cancelable

            counter++;
        }
        return counter;
    }
}
