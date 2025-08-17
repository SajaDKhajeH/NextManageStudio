using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.BackgroundServices.Notifications;

public sealed class BirthdaySmsSenderWorker : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<BirthdaySmsSenderWorker> _logger;
    INotificationTemplateRenderer _renderer;
    ISmsSender _sms;
    IStudioUnitOfWork _uow;
    DateTime? skipDay = null;


    public BirthdaySmsSenderWorker(IServiceProvider sp, ILogger<BirthdaySmsSenderWorker> logger)
    {
        _sp = sp;
        _logger = logger;

        using var scope = _sp.CreateScope();
        _uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
        _sms = scope.ServiceProvider.GetRequiredService<ISmsSender>();
        _renderer = scope.ServiceProvider.GetRequiredService<INotificationTemplateRenderer>();
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromHours(1); // در عمل: دقیقه‌ای/ساعتی
        await Task.Delay(delay, stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DateTime.Now.Hour > 20 || DateTime.Now.Hour < 9)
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

                using var scope = _sp.CreateScope();
                _uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
                _sms = scope.ServiceProvider.GetRequiredService<ISmsSender>();
                _renderer = scope.ServiceProvider.GetRequiredService<INotificationTemplateRenderer>();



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
                    if (template.SendToFather && template.Key == NotificationTemplateKeys.FatherBirthDate)
                    {
                        #region SendToFather
                        var fathers = await _uow.Families.IgnoreQueryFilters().Where
                            (x =>
                                x.TenantId == template.TenantId &&
                                x.Deleted == false &&
                                x.Active &&
                                x.Deleted == false &&
                                x.Father.BirthDateMiladi!.Value.Month == today.Month &&
                                x.Father.BirthDateMiladi!.Value.Day == today.Day
                            ).Select(x => x.Father).ToListAsync(stoppingToken);
                        totalCount += await SendNotificationsAsync(template.Id, template.TemplateText, fathers, stoppingToken);
                        #endregion
                    }
                    if (template.SendToMother && template.Key == NotificationTemplateKeys.MotherBirthDate)
                    {
                        #region SendToMother
                        var mothers = await _uow.Families.IgnoreQueryFilters().Where
                            (x =>
                                x.TenantId == template.TenantId &&
                                x.Deleted == false &&
                                x.Active &&
                                x.Deleted == false &&
                                x.Mother.BirthDateMiladi!.Value.Month == today.Month &&
                                x.Mother.BirthDateMiladi!.Value.Day == today.Day
                            ).Select(x => x.Mother).ToListAsync(stoppingToken);
                        totalCount += await SendNotificationsAsync(template.Id, template.TemplateText, mothers, stoppingToken);
                        #endregion
                    }
                }

                if (totalCount == 0)
                {
                    skipDay = DateTime.Now.Date;
                }

                await Task.Delay(delay, stoppingToken);
                continue;

            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // graceful shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "BirthdaySmsSenderWorker loop error.");
            }
        }
    }

    private async Task<int> SendNotificationsAsync(Guid templateId, string templateText, List<Person> persons, CancellationToken ct)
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
                [NotificationPlaceholder.FamilyTitle] = $"{person.FirstName} {person.LastName}"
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
                TenantId = person.TenantId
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
            await _uow.SaveChangesAsync();//not cancelable

            counter++;
        }
        return counter;
    }
}