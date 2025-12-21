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
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using Notification = Studio.Domain.Entities.Notification;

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
        var delay = TimeSpan.FromSeconds(60);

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

                var now = DateTime.Now;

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
                                  x.Key == NotificationTemplateKeys.ScheduleReminder &&
                                  (x.SendToFather || x.SendToMother)
                              ) ||
                              (
                                  x.Key == NotificationTemplateKeys.InvoiceUrl &&
                                  (x.SendToFather || x.SendToMother)
                              ) ||
                              (
                                  x.Key == NotificationTemplateKeys.DepositPaymentReminder &&
                                  (x.SendToFather || x.SendToMother)
                              ) ||
                              (
                                  x.Key == NotificationTemplateKeys.DepositPaymentExpired &&
                                  (x.SendToFather || x.SendToMother)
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
                        if (n.EntityName == nameof(Schedule))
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

                            if (template.Key == NotificationTemplateKeys.ScheduleReminder)
                            {
                                #region Send schedule reminder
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
                                            await SendNotificationsAsync(template.Id, template.TemplateText, ct,
                                                father);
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
                                            await SendNotificationsAsync(template.Id, template.TemplateText, ct,
                                                mother);
                                        }
                                    }
                                }
                                #endregion
                            }
                            else if (template.Key == NotificationTemplateKeys.DepositPaymentReminder)
                            {
                                #region Send schedule deposit pay reminder
                                var isPaid = await _uow.Transactions
                                  .IgnoreQueryFilters()
                                  .Where(x => x.TenantId == n.TenantId)
                                  .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                                  .Where(x => x.ScheduleId == schedule.Id)
                                  .Where(x => x.Deleted == false)
                                  .AnyAsync(ct);

                                if (isPaid)
                                {
                                    await SetSentAsync(n, ct);
                                    continue;
                                }

                                var hasActiveScheduleDepositPayUrl = await _uow.ShortUrls
                                            .IgnoreQueryFilters()
                                            .Where(x => x.TenantId == n.TenantId)
                                            .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
                                            .Where(x => x.TypeEntityId == schedule.Id)
                                            .Where(x => x.IsActive)
                                            .Where(x => x.ExpiresAt != null && x.ExpiresAt > now)
                                            .AnyAsync(ct);

                                if (!hasActiveScheduleDepositPayUrl)
                                {
                                    await SetSentAsync(n, ct);
                                    continue;
                                }

                                string templateText = n.CustomTemplateText;
                                if (string.IsNullOrEmpty(templateText))
                                {
                                    templateText = template.TemplateText;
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
                                            await SendNotificationsAsync(
                                                template.Id,
                                                templateText,
                                                ct,
                                                father);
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

                                            await SendNotificationsAsync(
                                                template.Id,
                                                templateText,
                                                ct,
                                                mother);
                                        }
                                    }
                                }
                                #endregion
                            }
                            else if (template.Key == NotificationTemplateKeys.DepositPaymentExpired)
                            {
                                #region Send cancel schedule for deposit not pay
                                var isPaid = await _uow.Transactions
                                    .IgnoreQueryFilters()
                                    .Where(x => x.TenantId == n.TenantId)
                                    .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                                    .Where(x => x.ScheduleId == schedule.Id)
                                    .Where(x => x.Deleted == false)
                                    .AnyAsync(ct);

                                if (isPaid)
                                {
                                    await SetSentAsync(n, ct);
                                    continue;
                                }

                                #region Cancel schedule
                                schedule.IsCanceled = true;
                                schedule.CancelTime = DateTime.Now;
                                schedule.CancelDesc = "لغو سیستمی به علت عدم پرداخت بیعانه";
                                var result = await _uow.SaveChangesAsync(ct);
                                if (!result.Success)
                                {
                                    continue;
                                }
                                #endregion

                                #region Set payment urls expired
                                var urls = await _uow.ShortUrls
                                            .IgnoreQueryFilters()
                                            .Where(x => x.TenantId == n.TenantId)
                                            .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
                                            .Where(x => x.TypeEntityId == schedule.Id)
                                            .Where(x => x.IsActive)
                                            .Where(x => x.ExpiresAt != null && x.ExpiresAt > now)
                                            .ToListAsync(ct);

                                foreach (var url in urls)
                                {
                                    url.IsActive = false;
                                    url.ExpiresAt = now;
                                }
                                if (urls.Any())
                                {
                                    result = await _uow.SaveChangesAsync(ct);
                                    if (!result.Success)
                                    {
                                        continue;
                                    }
                                }
                                #endregion



                                string templateText = n.CustomTemplateText;
                                if (string.IsNullOrEmpty(templateText))
                                {
                                    templateText = template.TemplateText;
                                }

                                #region Send schedule cancled to father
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
                                            await SendNotificationsAsync(
                                                template.Id,
                                                templateText,
                                                ct,
                                                father);
                                        }
                                    }
                                }
                                #endregion

                                #region Send schedule cancled to mother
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

                                            await SendNotificationsAsync(
                                                template.Id,
                                                templateText,
                                                ct,
                                                mother);
                                        }
                                    }
                                }
                                #endregion
                                #endregion
                            }
                        }
                        else if (n.EntityName == nameof(Invoice) && template.Key == NotificationTemplateKeys.InvoiceUrl)
                        {
                            var invoice = await _uow.Invoices
                                .IgnoreQueryFilters()
                                .Where(x => x.TenantId == template.TenantId)
                                .Where(x => x.Id == n.EntityId)
                                .SingleOrDefaultAsync(ct);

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
                                        await SendNotificationsAsync(template.Id, template.TemplateText, ct,
                                            father);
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
                                        await SendNotificationsAsync(template.Id, template.TemplateText, ct,
                                            mother);
                                    }
                                }
                            }
                        }
                    }

                    if (n.EntityName == nameof(Project))
                    {
                        var template = await _uow.NotificationTemplates
                            .IgnoreQueryFilters()
                            .Where(x => x.Id == n.TemplateId)
                            .Where(x => x.Active)
                            .Where(x => x.SendSms)
                            .Where(x => x.Deleted == false)
                            .Select(x => new
                            {
                                x.Id,
                                x.TenantId,
                                x.TemplateText,
                                x.SendToFather,
                                x.SendToMother,
                                x.Key
                            }).SingleOrDefaultAsync(ct);

                        if (template == null)
                        {
                            await SetSentAsync(n, ct);
                            continue;
                        }

                        if (template.Key is NotificationTemplateKeys.ProjectBeneficiaryReminder
                            or NotificationTemplateKeys.ProjectBeneficiaryCreateProject)
                        {
                            var project = await _uow.Projects
                                .IgnoreQueryFilters()
                                .Where(x => x.Id == n.EntityId)
                                .SingleOrDefaultAsync(ct);

                            if (project == null || project.Deleted)
                            {
                                await SetSentAsync(n, ct);
                                continue;
                            }

                            var beneficiaries = await _uow.ProjectExpenses
                                .IgnoreQueryFilters()
                                .Where(x => x.ProjectId == project.Id &&
                                            x.ProjectExpenseType == ProjectExpenseTypes.Beneficiary)
                                .Select(x => new { UserRoleId = x.ItemId, x.Description })
                                .ToListAsync(ct);

                            var familyTitle = await _uow.Families
                                .IgnoreQueryFilters()
                                .Where(x => x.Id == project.FamilyId)
                                .Select(x => x.Title)
                                .SingleAsync(ct);

                            var beneficiariesIds = beneficiaries.Select(x => x.UserRoleId).ToList();

                            var beneficiaryPersons = await _uow.UserRoles
                                .IgnoreQueryFilters()
                                .Where(x => beneficiariesIds.Contains(x.Id))
                                .Select(x => new PersonForSendSMS
                                {
                                    UserRoleId = x.Id,
                                    Id = x.UserId,
                                    Mobile = x.User.Mobile,
                                    FamilyTitle = familyTitle,
                                    TenantId = x.TenantId,
                                    PersonTitle = $"{x.User.FirstName} {x.User.LastName}"
                                }).ToArrayAsync(ct);
                            beneficiaryPersons = beneficiaryPersons
                                .Where(x => x.Mobile.IsValidMobile())
                                .ToArray();

                            var projectType = await _uow.Items
                                .IgnoreQueryFilters()
                                .Where(x => x.Id == project.ProjectTypeId)
                                .Select(x => x.Title)
                                .SingleAsync(ct);

                            foreach (var beneficiaryPerson in beneficiaryPersons)
                            {
                                var beneficiary = beneficiaries
                                    .Where(x => x.UserRoleId == beneficiaryPerson.UserRoleId)
                                    .FirstOrDefault();
                                if (beneficiary == null)
                                    continue;

                                var text = ProjectBeneficiaries.GenerateText(
                                    template.TemplateText,
                                    familyTitle,
                                    project.StartDate,
                                    projectType,
                                    NotificationTemplateKeyWords.PersonTitle,
                                    beneficiary.Description

                                );
                                await SendNotificationsAsync(template.Id, text, ct, beneficiaryPerson);
                            }
                        }
                    }

                    await SetSentAsync(n, ct);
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
        n.SentAt = DateTime.Now;
        await _uow.SaveChangesAsync(ct);
    }

    private async Task<int> SendNotificationsAsync(
        long templateId,
        string text,
        CancellationToken ct,
        params PersonForSendSMS[] persons)
    {
        int counter = 0;
        foreach (var person in persons)
        {
            var values = new Dictionary<NotificationPlaceholder, string>
            {
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle,
                [NotificationPlaceholder.PersonTitle] = person.PersonTitle,
            };

            text = _renderer.Render(text, values);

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

            var sendSMSRes = await _sms.SendSmsAsync(person.TenantId, person.Mobile, text, ct);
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

            await _uow.SaveChangesAsync(default); //not cancelable

            counter++;
        }

        return counter;
    }
}