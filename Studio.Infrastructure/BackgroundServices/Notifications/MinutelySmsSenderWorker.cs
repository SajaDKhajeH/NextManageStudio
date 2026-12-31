using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Dtos;
using Studio.Application.Features.Flows;
using Studio.Application.Features.Notification;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;
using System.Text;
using Notification = Studio.Domain.Entities.Notification;

namespace Studio.Infrastructure.BackgroundServices.Notifications;

#if DEBUG
public sealed class MinutelySmsSenderWorker(
    IServiceProvider _sp,
    ILogger<BirthdaySmsSenderWorker> _logger
    ) : BackgroundService
{
    private ISmsSender _sms = default!;
    private IStudioUnitOfWork _uow = default!;
    private INotificationTemplateRenderer _renderer = default!;
    // A held historical cutover row must not monopolize the first 100 positions forever.
    // This is a scan cursor only; delivery state remains in the database and restarts safely rescan.
    private DateTime _scanSendAt;
    private long _scanId;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        //#if DEBUG
        //        return;
        //#endif
        var delay = TimeSpan.FromSeconds(5);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(delay, ct);

                //if (!NotificationConfig.IsValidTimeForSendNotification())
                //{
                //    await Task.Delay(delay, ct);
                //    continue;
                //}


                await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(_sp, "minutely-sms", _logger, ct);
                if (instanceLock == null)
                    continue;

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
                        x.N.Canceled == false &&
                        x.N.SentAt == null &&
                        x.N.SendAt <= now)
                    .Where(x => x.N.SendAt > _scanSendAt || x.N.SendAt == _scanSendAt && x.N.Id > _scanId)
                    .OrderBy(x => x.N.SendAt).ThenBy(x => x.N.Id)
                    .Select(x => x.N)
                    .Take(100)
                    .ToListAsync(ct);

                if (!due.Any())
                {
                    _scanSendAt = DateTime.MinValue;
                    _scanId = 0;
                    continue;
                }
                _scanSendAt = due[^1].SendAt;
                _scanId = due[^1].Id;

                var templateIds = due.Where(x => x.TemplateId.HasValue).Select(x => x.TemplateId.Value).Distinct().ToList();
                var templates = await _uow.NotificationTemplates
                        .IgnoreQueryFilters()
                        .Where(x => templateIds.Contains(x.Id))
                        .Where(x => x.Deleted == false)
                        .AsNoTracking()
                        .Select(x => new NotificationTemplate
                        {
                            TenantId = x.TenantId,
                            Id = x.Id,
                            Key = x.Key,
                            SendToFather = x.SendToFather,
                            SendToMother = x.SendToMother,
                            TemplateText = x.TemplateText,
                            Active = x.Active,
                            SendSms = x.SendSms
                        }).ToListAsync(ct);

                // INFRA-01: each row is processed in its own scope and try/catch — one bad row (deleted template,
                // missing navigation, gateway error) no longer aborts the batch, and a failed SaveChanges cannot poison
                // the change tracker of the next row. Failures are counted; after MaxAttempts the row is cancelled so it
                // cannot hold the head of the queue (oldest SendAt first) for every tenant.
                foreach (var dueRow in due)
                {
                    var dueId = dueRow.Id;
                    // Serialize appointment edits/cancellation with the final eligibility check and delivery.
                    // The empty lock transaction has its own connection: SMS log saves below commit independently.
                    var locksAppointment = dueRow.EntityName == nameof(Schedule);
                    await using var appointmentLock = locksAppointment
                        ? await WorkerInstanceLock.TryAcquireResourceAsync(_sp, ScheduleNotificationLock.For(dueRow.TenantId), _logger, ct)
                        : null;
                    if (locksAppointment && appointmentLock == null)
                        continue;
                    using var rowScope = _sp.CreateScope();
                    _uow = rowScope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
                    _sms = rowScope.ServiceProvider.GetRequiredService<ISmsSender>();
                    _renderer = rowScope.ServiceProvider.GetRequiredService<INotificationTemplateRenderer>();
                    try
                    {
                        var n = await _uow.NotificationSchedules
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.Id == dueId && x.TenantId == dueRow.TenantId
                                && !x.Deleted && !x.Canceled && x.SentAt == null && x.SendAt <= now, ct);
                        if (n == null)
                            continue;

                        _uow.UseTenant(n.TenantId);
                        var appointments = rowScope.ServiceProvider.GetRequiredService<IScheduleNotifications>();
                        if (n.EntityName == nameof(ProjectTime) && !n.OperationId.HasValue)
                        {
                            // Legacy mis-scoped rows (no OperationId) must not be guessed into a Schedule or delivered.
                            // Rows staged by ProjectNotifications carry an OperationId and are delivered below.
                            _logger.LogWarning("ProjectTime queue row {NotificationScheduleId} requires explicit data review", n.Id);
                            continue;
                        }
                        // SMS of a flow: text and people come from the flow itself, never from a template.
                        if (n.FlowActionId.HasValue)
                        {
                            var (flowSms, flowCancelReason) = await rowScope.ServiceProvider.GetRequiredService<FlowSmsDelivery>().ResolveAsync(n, ct);
                            if (flowSms == null)
                            {
                                await SetCanceledAsync(n, flowCancelReason, ct);
                                continue;
                            }
                            await SendNotificationsAsync(
                                null,
                                flowSms.Text,
                                ct,
                                notificationScheduleId: n.Id,
                                createdById: n.CreatedById,
                                projectId: flowSms.ProjectId,
                                invoiceId: null,
                                scheduleId: flowSms.ScheduleId,
                                [.. flowSms.People.Select(x => x.Person)]);
                            await SetSentAsync(n, ct);
                            continue;
                        }
                        // Appointment messages never use a global NotificationTemplate: the row's TemplateKey plus the
                        // photo topic's settings (ProjectTypeNotificationTemplate) decide everything.
                        if (n.EntityName == nameof(Schedule)
                            && (ScheduleNotificationPlan.BroadcastKeys.Contains(n.TemplateKey)
                                || n.TemplateKey == ScheduleMessageCatalog.DepositLinkKind))
                        {
                            await rowScope.ServiceProvider.GetRequiredService<ScheduleNotificationDelivery>().ProcessAsync(n, ct);
                            continue;
                        }
                        if (n.EntityName == nameof(Schedule) && !ScheduleNotificationPlan.DepositKeys.Contains(n.TemplateKey))
                        {
                            await SetCanceledAsync(n, "نوع پیام نوبت معتبر نیست", ct);
                            continue;
                        }
                        var template = templates.FirstOrDefault(x => x.Id == n.TemplateId && x.TenantId == n.TenantId);
                        if (template == null && n.EntityName != nameof(Schedule))
                        {
                            await SetCanceledAsync(n, "template deleted", ct);
                            continue;
                        }
                        if (n.EntityName == nameof(Schedule))
                        {
                            var schedule = await _uow.Schedules
                                .IgnoreQueryFilters()
                                .Include(x => x.Family)
                                .Include(x => x.PhotoTopic)
                                .SingleOrDefaultAsync(x => x.Id == n.EntityId && x.TenantId == n.TenantId, ct);
                            if (schedule == null)
                            {
                                await SetCanceledAsync(n, "schedule == null", ct);
                                continue;
                            }
                            if (schedule.Deleted)
                            {
                                var desc = new StringBuilder("حذف نوبت،");
                                desc.Append($"توسط:{schedule.DeletedById}");
                                desc.Append($"زمان حذف:{schedule.DeletedTime}");
                                await SetCanceledAsync(n, desc.ToString(), ct);
                                continue;
                            }

                            if (schedule.IsCanceled)
                            {
                                var desc = new StringBuilder("لغو نوبت،");
                                desc.Append($"توسط:{schedule.CanceledById}");
                                desc.Append($"زمان لغو:{schedule.CancelTime}");
                                await SetCanceledAsync(n, desc.ToString(), ct);
                                continue;
                            }

                            // Deposit follow-ups have no on/off switch and their recipient was chosen in the
                            // payment popup; the topic setting only supplies the default text.
                            var setting = await _uow.ResolveScheduleMessageAsync(n.TemplateKey, schedule.Id, false, ct);
                            {
                                if (schedule.Family == null || schedule.Family.Deleted || schedule.Family.TenantId != n.TenantId
                                    || !n.PersonId.HasValue
                                    || schedule.Family.FatherId != n.PersonId && schedule.Family.MotherId != n.PersonId)
                                {
                                    await SetCanceledAsync(n, "گیرنده برای این نوبت معتبر نیست", ct);
                                    continue;
                                }
                            }

                            if (n.TemplateKey == NotificationTemplateKeys.DepositPaymentReminder)
                            {
                                #region Send schedule deposit pay reminder
                                var depositBalance = await _uow.Transactions
                                  .IgnoreQueryFilters()
                                  .Where(x => x.TenantId == n.TenantId)
                                  .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                                  .Where(x => x.ScheduleId == schedule.Id)
                                  .Where(x => x.Deleted == false)
                                  .SumAsync(x => (decimal?)x.BesPrice, ct) ?? 0;

                                if (depositBalance > 0)
                                {
                                    string desc = "بیعانه برای این نوبت قبلاً پرداخت شده";
                                    await SetCanceledAsync(n, desc, ct);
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
                                    string desc = "لینک پرداخت معتبری برای پرداخت بیعانه نوبت وجود ندارد";
                                    await SetCanceledAsync(n, desc, ct);
                                    continue;
                                }

                                string templateText = n.CustomTemplateText;
                                if (string.IsNullOrEmpty(templateText))
                                {
                                    templateText = setting.TemplateText;
                                }

                                var fatherId = schedule.Family.FatherId;

                                if (fatherId.HasValue && n.PersonId.HasValue && fatherId.Value == n.PersonId)
                                {
                                    var father = await GetFatherAsync(schedule.Family.Id, ct);

                                    if (father != null)
                                    {
                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            father);
                                    }
                                }

                                var motherId = schedule.Family.MotherId;

                                if (motherId.HasValue && n.PersonId.HasValue && motherId.Value == n.PersonId)
                                {
                                    var mother = await GetMotherAsync(schedule.Family.Id, ct);

                                    if (mother != null)
                                    {

                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            mother);
                                    }
                                }
                                #endregion
                            }
                            else if (n.TemplateKey == NotificationTemplateKeys.DepositPaymentExpired)
                            {
                                #region Send cancel schedule for deposit not pay
                                if (!await ScheduleDepositDeliveryPolicy.CanExpireAsync(_uow, n, ct))
                                {
                                    await SetCanceledAsync(n, "لینک پرداخت این عملیات به گیرنده تحویل نشده است", ct);
                                    continue;
                                }
                                // INFRA-06: "paid?" + cancel + expire links in one transaction under the same lock the
                                // payment callback takes before crediting a deposit (was: check-then-act without a lock —
                                // a payment verified in between left a paid but cancelled booking).
                                var expiry = await _uow.ExecuteInTransactionAsync(async txCt =>
                                {
                                    await _uow.AcquireExclusiveLockAsync(
                                        Studio.Application.Features.Transactions.ScheduleDepositLock.For(n.TenantId, schedule.Id), txCt);

                                    var balance = await _uow.Transactions
                                        .IgnoreQueryFilters()
                                        .Where(x => x.TenantId == n.TenantId)
                                        .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                                        .Where(x => x.ScheduleId == schedule.Id)
                                        .Where(x => x.Deleted == false)
                                        .SumAsync(x => (decimal?)x.BesPrice, txCt) ?? 0;
                                    if (balance > 0)
                                        return Result<bool>.Ok(true);

                                    var beforeAppointments = await appointments.CaptureSchedulesAsync([schedule.Id], txCt);
                                    if (!schedule.IsCanceled)
                                    {
                                        schedule.IsCanceled = true;
                                        schedule.CancelTime = DateTime.Now;
                                        schedule.CancelDesc = "لغو سیستمی به علت عدم پرداخت بیعانه";
                                        schedule.CanceledById = SeedConstants.AdminId;
                                    }

                                    var urls = await _uow.ShortUrls
                                        .IgnoreQueryFilters()
                                        .Where(x => x.TenantId == n.TenantId)
                                        .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
                                        .Where(x => x.TypeEntityId == schedule.Id)
                                        .Where(x => x.IsActive)
                                        .Where(x => x.ExpiresAt == null || x.ExpiresAt > now)
                                        .ToListAsync(txCt);
                                    foreach (var url in urls)
                                    {
                                        url.IsActive = false;
                                        url.ExpiresAt = now;
                                    }

                                    var saved = await _uow.SaveChangesAsync(txCt);
                                    if (!saved.Success)
                                        return saved.Failed<bool>();
                                    await appointments.StageAsync(beforeAppointments,
                                        await appointments.CaptureSchedulesAsync([schedule.Id], txCt), Guid.NewGuid(), txCt);
                                    saved = await _uow.SaveChangesAsync(txCt);
                                    return saved.Success ? Result<bool>.Ok(false) : saved.Failed<bool>();
                                }, ct);

                                if (!expiry.Success)
                                    throw new InvalidOperationException($"Deposit expiry of schedule {schedule.Id} was not saved: {expiry.Message}");
                                if (expiry.Data)
                                {
                                    await SetCanceledAsync(n, "بیعانه قبلاً پرداخت شده!", ct);
                                    continue;
                                }

                                string templateText = n.CustomTemplateText;
                                if (string.IsNullOrEmpty(templateText))
                                {
                                    templateText = setting.TemplateText;
                                }

                                #region Send schedule cancled to father
                                var fatherId = schedule.Family.FatherId;

                                if (fatherId.HasValue && n.PersonId.HasValue && fatherId.Value == n.PersonId)
                                {
                                    var father = await GetFatherAsync(schedule.Family.Id, ct);

                                    if (father != null)
                                    {
                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            father);
                                    }
                                }
                                #endregion

                                #region Send schedule cancled to mother
                                var motherId = schedule.Family.MotherId;

                                if (motherId.HasValue && n.PersonId.HasValue && motherId.Value == n.PersonId)
                                {
                                    var mother = await GetMotherAsync(schedule.Family.Id, ct);

                                    if (mother != null)
                                    {
                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            mother);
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
                                .Include(x => x.Family) // INFRA-01: no lazy loading — invoice.Family was always null
                                .Where(x => x.TenantId == template.TenantId)
                                .Where(x => x.Id == n.EntityId)
                                .SingleOrDefaultAsync(ct);

                            if (invoice == null)
                            {
                                await SetCanceledAsync(n, "invoice == null", ct);
                                continue;
                            }

                            if (invoice.Deleted)
                            {
                                string desc = $"فاکتور توسط {invoice.DeletedById} در تاریخ {invoice.DeletedTime} حذف شده";
                                await SetCanceledAsync(n, desc, ct);
                                continue;
                            }

                            // Both parents are read so a single-parent invoice notice can fall back to the other
                            // parent's mobile when the intended one has no valid number.
                            var (father, mother) = await GetInvoiceParentsAsync(invoice.Family.Id, ct);
                            foreach (var parent in ParentRecipientResolver.Resolve(template.SendToFather, template.SendToMother,
                                new ParentRecipientResolver.Parent(father?.Id, father?.Mobile ?? ""),
                                new ParentRecipientResolver.Parent(mother?.Id, mother?.Mobile ?? "")))
                            {
                                var person = parent.PersonId == father?.Id ? father : mother;
                                if (person == null)
                                    continue;
                                await SendNotificationsAsync(
                                    template.Id,
                                    template.TemplateText,
                                    ct,
                                    notificationScheduleId: n.Id,
                                    createdById: n.CreatedById,
                                    projectId: null,
                                    invoiceId: invoice.Id,
                                    scheduleId: null,
                                    person);
                            }
                        }
                        else if (n.EntityName == nameof(ProjectTime))
                        {
                            // Per-time staff reminder staged by ProjectNotifications.
                            if (!template.Active || template.Key != NotificationTemplateKeys.ProjectBeneficiaryReminder)
                            {
                                await SetCanceledAsync(n, "پیام یادآوری عوامل پروژه غیرفعال است", ct);
                                continue;
                            }
                            var (plan, cancelReason) = await ProjectTimeBeneficiaries.ResolveAsync(
                                _uow, n.TenantId, n.EntityId, template.TemplateText, ct);
                            if (plan == null)
                            {
                                await SetCanceledAsync(n, cancelReason, ct);
                                continue;
                            }
                            await SendNotificationsAsync(
                                template.Id,
                                plan.Text,
                                ct,
                                notificationScheduleId: n.Id,
                                createdById: n.CreatedById,
                                projectId: plan.ProjectId,
                                invoiceId: null,
                                scheduleId: null,
                                [.. plan.Persons]);
                        }
                        else if (n.EntityName == nameof(Project))
                        {
                            if (!template.Active)
                            {
                                await SetCanceledAsync(n, "پیام پیشفرض غیرفعال است!", ct);
                                continue;
                            }

                            if (template.Key is NotificationTemplateKeys.ProjectBeneficiaryReminder
                                or NotificationTemplateKeys.ProjectBeneficiaryCreateProject)
                            {
                                var project = await _uow.Projects
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == n.EntityId)
                                    .Select(x => new
                                    {
                                        x.Deleted,
                                        x.Id,
                                        x.FamilyId,
                                        TypeIds = x.ProjectProjectTypes.Select(y => y.ProjectTypeId).ToList(),
                                        x.DeletedById,
                                        x.DeletedTime
                                    }).SingleOrDefaultAsync(ct);

                                if (project == null)
                                {
                                    await SetCanceledAsync(n, "project == null", ct);
                                    continue;
                                }

                                if (project.Deleted)
                                {
                                    string desc = $"پروژه توسط {project.DeletedById} در تاریخ {project.DeletedTime} حذف شده";
                                    await SetCanceledAsync(n, desc, ct);
                                    continue;
                                }


                                var times = await _uow.ProjectTimes
                                    .IgnoreQueryFilters()
                                    .Where(x => x.ProjectId == project.Id && x.StaffsActive)
                                    .Select(x => new
                                    {
                                        x.Staffs,
                                        x.Date,
                                        x.Time,
                                        LocationTitle = x.Location.Title,
                                        HallTitle = x.Hall.Title
                                    })
                                    .ToListAsync(ct);

                                var family = await _uow.Families
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == project.FamilyId)
                                    .Select(x => new
                                    {
                                        x.Title,
                                        FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                                        MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
                                    }).SingleAsync(ct);

                                foreach (var time in times)
                                {
                                    var beneficiariesIds = time.Staffs.Select(x => x.StaffUserRoleId).ToList();

                                    var beneficiaryPersons = await _uow.UserRoles
                                        .IgnoreQueryFilters()
                                        .Where(x => beneficiariesIds.Contains(x.Id))
                                        .Select(x => new PersonForSendSMS
                                        {
                                            UserRoleId = x.Id,
                                            Id = x.UserId,
                                            Mobile = x.User.Mobile,
                                            FamilyTitle = family.Title,
                                            TenantId = x.TenantId,
                                            PersonTitle = $"{x.User.FirstName} {x.User.LastName}"
                                        }).ToArrayAsync(ct);
                                    beneficiaryPersons = beneficiaryPersons
                                        .Where(x => x.Mobile.IsValidMobile())
                                        .DistinctBy(x => x.Id) // two roles on the time, one SMS
                                        .ToArray();

                                    var projectType = string.Join(",", await _uow.Items
                                        .IgnoreQueryFilters()
                                        .Where(x => project.TypeIds.Contains(x.Id))
                                        .Select(x => x.Title)
                                        .ToListAsync(ct));

                                    foreach (var beneficiaryPerson in beneficiaryPersons)
                                    {
                                        var text = ProjectBeneficiaries.GenerateText(
                                             template.TemplateText,
                                             family.Title,
                                             time.Date,
                                             time.Time.ToTime(),
                                             time.LocationTitle,
                                             time.HallTitle,
                                             projectType,
                                             NotificationTemplateKeyWords.PersonTitle,
                                             family.FatherMobile,
                                             family.MotherMobile);

                                        await SendNotificationsAsync(
                                            template.Id,
                                            text,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: project.Id,
                                            invoiceId: null,
                                            scheduleId: null,
                                            beneficiaryPerson);
                                    }
                                }
                            }
                        }

                        await SetSentAsync(n, ct);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Notification schedule {NotificationScheduleId} failed", dueId);
                        await RecordFailureAsync(dueId, ex);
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

    /// <summary>Both parents for an invoice notice; the recipient resolver decides who can actually be texted.</summary>
    private async Task<(PersonForSendSMS? Father, PersonForSendSMS? Mother)> GetInvoiceParentsAsync(long familyId, CancellationToken ct)
    {
        var family = await _uow.Families
            .IgnoreQueryFilters()
            .Where(x => x.Id == familyId)
            .Select(x => new
            {
                x.Title,
                x.TenantId,
                x.FatherId,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                x.MotherId,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return (null, null);

        PersonForSendSMS? Make(long? id, string mobile) => id.HasValue
            ? new PersonForSendSMS { Id = id.Value, Mobile = mobile, FamilyTitle = family.Title, TenantId = family.TenantId }
            : null;
        return (Make(family.FatherId, family.FatherMobile), Make(family.MotherId, family.MotherMobile));
    }

    private async Task<PersonForSendSMS?> GetMotherAsync(long familyId, CancellationToken ct)
    {
        var mother = await _uow.Families
                .IgnoreQueryFilters()
                .Where(x => x.Id == familyId && x.MotherId != null)
                .Select(x => new PersonForSendSMS
                {
                    Id = x.MotherId!.Value,
                    FamilyTitle = x.Title,
                    Mobile = x.Mother!.Mobile,
                    TenantId = x.TenantId
                }).SingleOrDefaultAsync(ct);

        if (mother != null)
        {
            if (!mother.Mobile.IsValidMobile())
                return null;
        }

        return mother;
    }

    private async Task<PersonForSendSMS?> GetFatherAsync(long familyId, CancellationToken ct)
    {
        var father = await _uow.Families
                                        .IgnoreQueryFilters()
                                        .Where(x => x.Id == familyId && x.FatherId != null)
                                        .Select(x => new PersonForSendSMS
                                        {
                                            Id = x.FatherId!.Value,
                                            FamilyTitle = x.Title,
                                            Mobile = x.Father.Mobile,
                                            TenantId = x.TenantId
                                        }).SingleOrDefaultAsync(ct);
        if (father != null)
        {
            if (!father.Mobile.IsValidMobile())
                return null;
        }

        return father;
    }

    private const int MaxAttempts = 5;

    /// <summary>Counts a failed attempt in a fresh scope; cancels the row after <see cref="MaxAttempts"/>.</summary>
    private async Task RecordFailureAsync(long notificationScheduleId, Exception ex)
    {
        try
        {
            using var scope = _sp.CreateScope();
            var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
            var row = await uow.NotificationSchedules
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == notificationScheduleId, CancellationToken.None);
            if (row == null)
                return;

            row.FailCount++;
            var error = $"{ex.GetType().Name}: {ex.Message}";
            row.LastError = error.Length > 1000 ? error[..1000] : error;
            if (row.FailCount >= MaxAttempts)
            {
                row.Canceled = true;
                row.CanceledById = SeedConstants.AdminId;
                row.CanceledTime = DateTime.Now;
                row.CancelDesc = $"ارسال پس از {MaxAttempts} تلاش ناموفق متوقف شد";
                _logger.LogWarning("Notification schedule {NotificationScheduleId} cancelled after {Attempts} failed attempts",
                    notificationScheduleId, row.FailCount);
            }
            await uow.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception recordEx)
        {
            _logger.LogError(recordEx, "Could not record the failure of notification schedule {NotificationScheduleId}",
                notificationScheduleId);
        }
    }

    private async Task SetSentAsync(NotificationSchedule n, CancellationToken ct)
    {
        n.SentAt = DateTime.Now;
        await _uow.SaveChangesAsync(ct);
    }
    private async Task SetCanceledAsync(
        NotificationSchedule n,
        string desc,
        CancellationToken ct)
    {
        n.Canceled = true;
        n.CanceledById = SeedConstants.AdminId;
        n.CanceledTime = DateTime.Now;
        n.CancelDesc = desc;
        await _uow.SaveChangesAsync(ct);
    }
    static bool randomSuccess = false;
    private async Task<int> SendNotificationsAsync(
        long? templateId,
        string text,
        CancellationToken ct,
        long notificationScheduleId,
        long createdById,
        long? projectId = null,
        long? invoiceId = null,
        long? scheduleId = null,
        params PersonForSendSMS[] persons)
    {
        int counter = 0;
        foreach (var person in persons)
        {
            // INFRA-06: at most once per (schedule row, person) — a re-run after a crash between the SMS and SentAt, or a
            // second instance, must not send again (the per-tick instance lock serializes runs, so this check cannot race).
            var alreadyCreated = await _uow.Notifications
                .IgnoreQueryFilters()
                .AnyAsync(x => x.NotificationScheduleId == notificationScheduleId && x.PersonId == person.Id, ct);
            if (alreadyCreated)
                continue;

            var values = new Dictionary<NotificationPlaceholder, string>
            {
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle,
                [NotificationPlaceholder.PersonTitle] = person.PersonTitle,
            };

            // Rendered per person (the template was overwritten, so the second parent got the first one's text).
            var rendered = _renderer.Render(text, values);

            var notif = Notification.Full
            (
                person.TenantId,
                person.Mobile,
                rendered,
                person.Id,
                templateId,
                createdById,
                projectId,
                notificationScheduleId,
                invoiceId,
                scheduleId
            );
            _uow.Notifications.Add(notif);

            var notifSaveRes = await _uow.SaveChangesAsync(ct);
            if (notifSaveRes.ErrorType == ErrorType.Conflict)
                continue; // created concurrently by another run — already handled
            if (notifSaveRes.IsFailure)
                // INFRA-06: was "return 0" and the row was still marked sent — the notification was silently lost.
                throw new InvalidOperationException($"Notification for schedule row {notificationScheduleId} was not saved: {notifSaveRes.Message}");

            var sendSMSRes = new Result<SendSmsResult>
            {
                Success = false,
                ErrorType = ErrorType.Failure,
                Message = "random error"
            };
            if (randomSuccess)
            {
                sendSMSRes = new Result<SendSmsResult>
                {
                    Success = true,
                    Data = new SendSmsResult
                    {
                        Cost = 1100,
                        MessageId = Guid.NewGuid().ToString("N")
                    }
                };
            }

            randomSuccess = !randomSuccess;
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }
            await _uow.SaveChangesAsync(default); //not cancelable

            counter++;
        }

        return counter;
    }
}
#else
public sealed class MinutelySmsSenderWorker(
    IServiceProvider _sp,
    ILogger<BirthdaySmsSenderWorker> _logger
    ) : BackgroundService
{
    private ISmsSender _sms = default!;
    private IStudioUnitOfWork _uow = default!;
    private INotificationTemplateRenderer _renderer = default!;
    // A held historical cutover row must not monopolize the first 100 positions forever.
    // This is a scan cursor only; delivery state remains in the database and restarts safely rescan.
    private DateTime _scanSendAt;
    private long _scanId;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(59);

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


                await using var instanceLock = await WorkerInstanceLock.TryAcquireAsync(_sp, "minutely-sms", _logger, ct);
                if (instanceLock == null)
                    continue;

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
                        x.N.Canceled == false &&
                        x.N.SentAt == null &&
                        x.N.SendAt <= now)
                    .Where(x => x.N.SendAt > _scanSendAt || x.N.SendAt == _scanSendAt && x.N.Id > _scanId)
                    .OrderBy(x => x.N.SendAt).ThenBy(x => x.N.Id)
                    .Select(x => x.N)
                    .Take(100)
                    .ToListAsync(ct);

                if (!due.Any())
                {
                    _scanSendAt = DateTime.MinValue;
                    _scanId = 0;
                    continue;
                }
                _scanSendAt = due[^1].SendAt;
                _scanId = due[^1].Id;

                var templateIds = due.Where(x => x.TemplateId.HasValue).Select(x => x.TemplateId.Value).Distinct().ToList();
                var templates = await _uow.NotificationTemplates
                        .IgnoreQueryFilters()
                        .Where(x => templateIds.Contains(x.Id))
                        .Where(x => x.Deleted == false)
                        .AsNoTracking()
                        .Select(x => new NotificationTemplate
                        {
                            TenantId = x.TenantId,
                            Id = x.Id,
                            Key = x.Key,
                            SendToFather = x.SendToFather,
                            SendToMother = x.SendToMother,
                            TemplateText = x.TemplateText,
                            Active = x.Active,
                            SendSms = x.SendSms
                        }).ToListAsync(ct);

                // INFRA-01: each row is processed in its own scope and try/catch — one bad row (deleted template,
                // missing navigation, gateway error) no longer aborts the batch, and a failed SaveChanges cannot poison
                // the change tracker of the next row. Failures are counted; after MaxAttempts the row is cancelled so it
                // cannot hold the head of the queue (oldest SendAt first) for every tenant.
                foreach (var dueRow in due)
                {
                    var dueId = dueRow.Id;
                    // Serialize appointment edits/cancellation with the final eligibility check and delivery.
                    // The empty lock transaction has its own connection: SMS log saves below commit independently.
                    var locksAppointment = dueRow.EntityName == nameof(Schedule);
                    await using var appointmentLock = locksAppointment
                        ? await WorkerInstanceLock.TryAcquireResourceAsync(_sp, ScheduleNotificationLock.For(dueRow.TenantId), _logger, ct)
                        : null;
                    if (locksAppointment && appointmentLock == null)
                        continue;
                    using var rowScope = _sp.CreateScope();
                    _uow = rowScope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
                    _sms = rowScope.ServiceProvider.GetRequiredService<ISmsSender>();
                    _renderer = rowScope.ServiceProvider.GetRequiredService<INotificationTemplateRenderer>();
                    try
                    {
                        var n = await _uow.NotificationSchedules
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.Id == dueId && x.TenantId == dueRow.TenantId
                                && !x.Deleted && !x.Canceled && x.SentAt == null && x.SendAt <= now, ct);
                        if (n == null)
                            continue;

                        _uow.UseTenant(n.TenantId);
                        var appointments = rowScope.ServiceProvider.GetRequiredService<IScheduleNotifications>();
                        if (n.EntityName == nameof(ProjectTime) && !n.OperationId.HasValue)
                        {
                            // Legacy mis-scoped rows (no OperationId) must not be guessed into a Schedule or delivered.
                            // Rows staged by ProjectNotifications carry an OperationId and are delivered below.
                            _logger.LogWarning("ProjectTime queue row {NotificationScheduleId} requires explicit data review", n.Id);
                            continue;
                        }
                        // SMS of a flow: text and people come from the flow itself, never from a template.
                        if (n.FlowActionId.HasValue)
                        {
                            var (flowSms, flowCancelReason) = await rowScope.ServiceProvider.GetRequiredService<FlowSmsDelivery>().ResolveAsync(n, ct);
                            if (flowSms == null)
                            {
                                await SetCanceledAsync(n, flowCancelReason, ct);
                                continue;
                            }
                            await SendNotificationsAsync(
                                null,
                                flowSms.Text,
                                ct,
                                notificationScheduleId: n.Id,
                                createdById: n.CreatedById,
                                projectId: flowSms.ProjectId,
                                invoiceId: null,
                                scheduleId: flowSms.ScheduleId,
                                [.. flowSms.People.Select(x => x.Person)]);
                            await SetSentAsync(n, ct);
                            continue;
                        }
                        // Appointment messages never use a global NotificationTemplate: the row's TemplateKey plus the
                        // photo topic's settings (ProjectTypeNotificationTemplate) decide everything.
                        if (n.EntityName == nameof(Schedule)
                            && (ScheduleNotificationPlan.BroadcastKeys.Contains(n.TemplateKey)
                                || n.TemplateKey == ScheduleMessageCatalog.DepositLinkKind))
                        {
                            await rowScope.ServiceProvider.GetRequiredService<ScheduleNotificationDelivery>().ProcessAsync(n, ct);
                            continue;
                        }
                        if (n.EntityName == nameof(Schedule) && !ScheduleNotificationPlan.DepositKeys.Contains(n.TemplateKey))
                        {
                            await SetCanceledAsync(n, "نوع پیام نوبت معتبر نیست", ct);
                            continue;
                        }
                        var template = templates.FirstOrDefault(x => x.Id == n.TemplateId && x.TenantId == n.TenantId);
                        if (template == null && n.EntityName != nameof(Schedule))
                        {
                            await SetCanceledAsync(n, "template deleted", ct);
                            continue;
                        }
                        if (n.EntityName == nameof(Schedule))
                        {
                            var schedule = await _uow.Schedules
                                .IgnoreQueryFilters()
                                .Include(x => x.Family)
                                .Include(x => x.PhotoTopic)
                                .SingleOrDefaultAsync(x => x.Id == n.EntityId && x.TenantId == n.TenantId, ct);
                            if (schedule == null)
                            {
                                await SetCanceledAsync(n, "schedule == null", ct);
                                continue;
                            }
                            if (schedule.Deleted)
                            {
                                var desc = new StringBuilder("حذف نوبت،");
                                desc.Append($"توسط:{schedule.DeletedById}");
                                desc.Append($"زمان حذف:{schedule.DeletedTime}");
                                await SetCanceledAsync(n, desc.ToString(), ct);
                                continue;
                            }

                            if (schedule.IsCanceled)
                            {
                                var desc = new StringBuilder("لغو نوبت،");
                                desc.Append($"توسط:{schedule.CanceledById}");
                                desc.Append($"زمان لغو:{schedule.CancelTime}");
                                await SetCanceledAsync(n, desc.ToString(), ct);
                                continue;
                            }

                            // Deposit follow-ups have no on/off switch and their recipient was chosen in the
                            // payment popup; the topic setting only supplies the default text.
                            var setting = await _uow.ResolveScheduleMessageAsync(n.TemplateKey, schedule.Id, false, ct);
                            {
                                if (schedule.Family == null || schedule.Family.Deleted || schedule.Family.TenantId != n.TenantId
                                    || !n.PersonId.HasValue
                                    || schedule.Family.FatherId != n.PersonId && schedule.Family.MotherId != n.PersonId)
                                {
                                    await SetCanceledAsync(n, "گیرنده برای این نوبت معتبر نیست", ct);
                                    continue;
                                }
                            }

                            if (n.TemplateKey == NotificationTemplateKeys.DepositPaymentReminder)
                            {
                                #region Send schedule deposit pay reminder
                                var depositBalance = await _uow.Transactions
                                  .IgnoreQueryFilters()
                                  .Where(x => x.TenantId == n.TenantId)
                                  .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                                  .Where(x => x.ScheduleId == schedule.Id)
                                  .Where(x => x.Deleted == false)
                                  .SumAsync(x => (decimal?)x.BesPrice, ct) ?? 0;

                                if (depositBalance > 0)
                                {
                                    string desc = "بیعانه برای این نوبت قبلاً پرداخت شده";
                                    await SetCanceledAsync(n, desc, ct);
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
                                    string desc = "لینک پرداخت معتبری برای پرداخت بیعانه نوبت وجود ندارد";
                                    await SetCanceledAsync(n, desc, ct);
                                    continue;
                                }

                                string templateText = n.CustomTemplateText;
                                if (string.IsNullOrEmpty(templateText))
                                {
                                    templateText = setting.TemplateText;
                                }

                                var fatherId = schedule.Family.FatherId;

                                if (fatherId.HasValue && n.PersonId.HasValue && fatherId.Value == n.PersonId)
                                {
                                    var father = await GetFatherAsync(schedule.Family.Id, ct);

                                    if (father != null)
                                    {
                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            father);
                                    }
                                }

                                var motherId = schedule.Family.MotherId;

                                if (motherId.HasValue && n.PersonId.HasValue && motherId.Value == n.PersonId)
                                {
                                    var mother = await GetMotherAsync(schedule.Family.Id, ct);

                                    if (mother != null)
                                    {

                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            mother);
                                    }
                                }
                                #endregion
                            }
                            else if (n.TemplateKey == NotificationTemplateKeys.DepositPaymentExpired)
                            {
                                #region Send cancel schedule for deposit not pay
                                if (!await ScheduleDepositDeliveryPolicy.CanExpireAsync(_uow, n, ct))
                                {
                                    await SetCanceledAsync(n, "لینک پرداخت این عملیات به گیرنده تحویل نشده است", ct);
                                    continue;
                                }
                                // INFRA-06: "paid?" + cancel + expire links in one transaction under the same lock the
                                // payment callback takes before crediting a deposit (was: check-then-act without a lock —
                                // a payment verified in between left a paid but cancelled booking).
                                var expiry = await _uow.ExecuteInTransactionAsync(async txCt =>
                                {
                                    await _uow.AcquireExclusiveLockAsync(
                                        Studio.Application.Features.Transactions.ScheduleDepositLock.For(n.TenantId, schedule.Id), txCt);

                                    var balance = await _uow.Transactions
                                        .IgnoreQueryFilters()
                                        .Where(x => x.TenantId == n.TenantId)
                                        .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
                                        .Where(x => x.ScheduleId == schedule.Id)
                                        .Where(x => x.Deleted == false)
                                        .SumAsync(x => (decimal?)x.BesPrice, txCt) ?? 0;
                                    if (balance > 0)
                                        return Result<bool>.Ok(true);

                                    var beforeAppointments = await appointments.CaptureSchedulesAsync([schedule.Id], txCt);
                                    if (!schedule.IsCanceled)
                                    {
                                        schedule.IsCanceled = true;
                                        schedule.CancelTime = DateTime.Now;
                                        schedule.CancelDesc = "لغو سیستمی به علت عدم پرداخت بیعانه";
                                        schedule.CanceledById = SeedConstants.AdminId;
                                    }

                                    var urls = await _uow.ShortUrls
                                        .IgnoreQueryFilters()
                                        .Where(x => x.TenantId == n.TenantId)
                                        .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
                                        .Where(x => x.TypeEntityId == schedule.Id)
                                        .Where(x => x.IsActive)
                                        .Where(x => x.ExpiresAt == null || x.ExpiresAt > now)
                                        .ToListAsync(txCt);
                                    foreach (var url in urls)
                                    {
                                        url.IsActive = false;
                                        url.ExpiresAt = now;
                                    }

                                    var saved = await _uow.SaveChangesAsync(txCt);
                                    if (!saved.Success)
                                        return saved.Failed<bool>();
                                    await appointments.StageAsync(beforeAppointments,
                                        await appointments.CaptureSchedulesAsync([schedule.Id], txCt), Guid.NewGuid(), txCt);
                                    saved = await _uow.SaveChangesAsync(txCt);
                                    return saved.Success ? Result<bool>.Ok(false) : saved.Failed<bool>();
                                }, ct);

                                if (!expiry.Success)
                                    throw new InvalidOperationException($"Deposit expiry of schedule {schedule.Id} was not saved: {expiry.Message}");
                                if (expiry.Data)
                                {
                                    await SetCanceledAsync(n, "بیعانه قبلاً پرداخت شده!", ct);
                                    continue;
                                }

                                string templateText = n.CustomTemplateText;
                                if (string.IsNullOrEmpty(templateText))
                                {
                                    templateText = setting.TemplateText;
                                }

                                #region Send schedule cancled to father
                                var fatherId = schedule.Family.FatherId;

                                if (fatherId.HasValue && n.PersonId.HasValue && fatherId.Value == n.PersonId)
                                {
                                    var father = await GetFatherAsync(schedule.Family.Id, ct);

                                    if (father != null)
                                    {
                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            father);
                                    }
                                }
                                #endregion

                                #region Send schedule cancled to mother
                                var motherId = schedule.Family.MotherId;

                                if (motherId.HasValue && n.PersonId.HasValue && motherId.Value == n.PersonId)
                                {
                                    var mother = await GetMotherAsync(schedule.Family.Id, ct);

                                    if (mother != null)
                                    {
                                        await SendNotificationsAsync(
                                            null,
                                            templateText,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: null,
                                            invoiceId: null,
                                            scheduleId: schedule.Id,
                                            mother);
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
                                .Include(x => x.Family) // INFRA-01: no lazy loading — invoice.Family was always null
                                .Where(x => x.TenantId == template.TenantId)
                                .Where(x => x.Id == n.EntityId)
                                .SingleOrDefaultAsync(ct);

                            if (invoice == null)
                            {
                                await SetCanceledAsync(n, "invoice == null", ct);
                                continue;
                            }

                            if (invoice.Deleted)
                            {
                                string desc = $"فاکتور توسط {invoice.DeletedById} در تاریخ {invoice.DeletedTime} حذف شده";
                                await SetCanceledAsync(n, desc, ct);
                                continue;
                            }

                            // Both parents are read so a single-parent invoice notice can fall back to the other
                            // parent's mobile when the intended one has no valid number.
                            var (father, mother) = await GetInvoiceParentsAsync(invoice.Family.Id, ct);
                            foreach (var parent in ParentRecipientResolver.Resolve(template.SendToFather, template.SendToMother,
                                new ParentRecipientResolver.Parent(father?.Id, father?.Mobile ?? ""),
                                new ParentRecipientResolver.Parent(mother?.Id, mother?.Mobile ?? "")))
                            {
                                var person = parent.PersonId == father?.Id ? father : mother;
                                if (person == null)
                                    continue;
                                await SendNotificationsAsync(
                                    template.Id,
                                    template.TemplateText,
                                    ct,
                                    notificationScheduleId: n.Id,
                                    createdById: n.CreatedById,
                                    projectId: null,
                                    invoiceId: invoice.Id,
                                    scheduleId: null,
                                    person);
                            }
                        }
                        else if (n.EntityName == nameof(ProjectTime))
                        {
                            // Per-time staff reminder staged by ProjectNotifications.
                            if (!template.Active || template.Key != NotificationTemplateKeys.ProjectBeneficiaryReminder)
                            {
                                await SetCanceledAsync(n, "پیام یادآوری عوامل پروژه غیرفعال است", ct);
                                continue;
                            }
                            var (plan, cancelReason) = await ProjectTimeBeneficiaries.ResolveAsync(
                                _uow, n.TenantId, n.EntityId, template.TemplateText, ct);
                            if (plan == null)
                            {
                                await SetCanceledAsync(n, cancelReason, ct);
                                continue;
                            }
                            await SendNotificationsAsync(
                                template.Id,
                                plan.Text,
                                ct,
                                notificationScheduleId: n.Id,
                                createdById: n.CreatedById,
                                projectId: plan.ProjectId,
                                invoiceId: null,
                                scheduleId: null,
                                [.. plan.Persons]);
                        }
                        else if (n.EntityName == nameof(Project))
                        {
                            if (!template.Active)
                            {
                                await SetCanceledAsync(n, "پیام پیشفرض غیرفعال است!", ct);
                                continue;
                            }

                            if (template.Key is NotificationTemplateKeys.ProjectBeneficiaryReminder
                                or NotificationTemplateKeys.ProjectBeneficiaryCreateProject)
                            {
                                var project = await _uow.Projects
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == n.EntityId)
                                    .Select(x => new
                                    {
                                        x.Deleted,
                                        x.Id,
                                        x.FamilyId,
                                        TypeIds = x.ProjectProjectTypes.Select(y => y.ProjectTypeId).ToList(),
                                        x.DeletedById,
                                        x.DeletedTime
                                    }).SingleOrDefaultAsync(ct);

                                if (project == null)
                                {
                                    await SetCanceledAsync(n, "project == null", ct);
                                    continue;
                                }

                                if (project.Deleted)
                                {
                                    string desc = $"پروژه توسط {project.DeletedById} در تاریخ {project.DeletedTime} حذف شده";
                                    await SetCanceledAsync(n, desc, ct);
                                    continue;
                                }


                                var times = await _uow.ProjectTimes
                                    .IgnoreQueryFilters()
                                    .Where(x => x.ProjectId == project.Id && x.StaffsActive)
                                    .Select(x => new
                                    {
                                        x.Staffs,
                                        x.Date,
                                        x.Time,
                                        LocationTitle = x.Location.Title,
                                        HallTitle = x.Hall.Title
                                    })
                                    .ToListAsync(ct);

                                var family = await _uow.Families
                                    .IgnoreQueryFilters()
                                    .Where(x => x.Id == project.FamilyId)
                                    .Select(x => new
                                    {
                                        x.Title,
                                        FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                                        MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
                                    }).SingleAsync(ct);

                                foreach (var time in times)
                                {
                                    var beneficiariesIds = time.Staffs.Select(x => x.StaffUserRoleId).ToList();

                                    var beneficiaryPersons = await _uow.UserRoles
                                        .IgnoreQueryFilters()
                                        .Where(x => beneficiariesIds.Contains(x.Id))
                                        .Select(x => new PersonForSendSMS
                                        {
                                            UserRoleId = x.Id,
                                            Id = x.UserId,
                                            Mobile = x.User.Mobile,
                                            FamilyTitle = family.Title,
                                            TenantId = x.TenantId,
                                            PersonTitle = $"{x.User.FirstName} {x.User.LastName}"
                                        }).ToArrayAsync(ct);
                                    beneficiaryPersons = beneficiaryPersons
                                        .Where(x => x.Mobile.IsValidMobile())
                                        .DistinctBy(x => x.Id) // two roles on the time, one SMS
                                        .ToArray();

                                    var projectType = string.Join(",", await _uow.Items
                                        .IgnoreQueryFilters()
                                        .Where(x => project.TypeIds.Contains(x.Id))
                                        .Select(x => x.Title)
                                        .ToListAsync(ct));

                                    foreach (var beneficiaryPerson in beneficiaryPersons)
                                    {
                                        var text = ProjectBeneficiaries.GenerateText(
                                             template.TemplateText,
                                             family.Title,
                                             time.Date,
                                             time.Time.ToTime(),
                                             time.LocationTitle,
                                             time.HallTitle,
                                             projectType,
                                             NotificationTemplateKeyWords.PersonTitle,
                                             family.FatherMobile,
                                             family.MotherMobile);

                                        await SendNotificationsAsync(
                                            template.Id,
                                            text,
                                            ct,
                                            notificationScheduleId: n.Id,
                                            createdById: n.CreatedById,
                                            projectId: project.Id,
                                            invoiceId: null,
                                            scheduleId: null,
                                            beneficiaryPerson);
                                    }
                                }
                            }
                        }

                        await SetSentAsync(n, ct);
                    }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Notification schedule {NotificationScheduleId} failed", dueId);
                        await RecordFailureAsync(dueId, ex);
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

    /// <summary>Both parents for an invoice notice; the recipient resolver decides who can actually be texted.</summary>
    private async Task<(PersonForSendSMS? Father, PersonForSendSMS? Mother)> GetInvoiceParentsAsync(long familyId, CancellationToken ct)
    {
        var family = await _uow.Families
            .IgnoreQueryFilters()
            .Where(x => x.Id == familyId)
            .Select(x => new
            {
                x.Title,
                x.TenantId,
                x.FatherId,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                x.MotherId,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return (null, null);

        PersonForSendSMS? Make(long? id, string mobile) => id.HasValue
            ? new PersonForSendSMS { Id = id.Value, Mobile = mobile, FamilyTitle = family.Title, TenantId = family.TenantId }
            : null;
        return (Make(family.FatherId, family.FatherMobile), Make(family.MotherId, family.MotherMobile));
    }

    private async Task<PersonForSendSMS?> GetMotherAsync(long familyId, CancellationToken ct)
    {
        var mother = await _uow.Families
                .IgnoreQueryFilters()
                .Where(x => x.Id == familyId && x.MotherId != null)
                .Select(x => new PersonForSendSMS
                {
                    Id = x.MotherId!.Value,
                    FamilyTitle = x.Title,
                    Mobile = x.Mother!.Mobile,
                    TenantId = x.TenantId
                }).SingleOrDefaultAsync(ct);

        if (mother != null)
        {
            if (!mother.Mobile.IsValidMobile())
                return null;
        }

        return mother;
    }

    private async Task<PersonForSendSMS?> GetFatherAsync(long familyId, CancellationToken ct)
    {
        var father = await _uow.Families
                                        .IgnoreQueryFilters()
                                        .Where(x => x.Id == familyId && x.FatherId != null)
                                        .Select(x => new PersonForSendSMS
                                        {
                                            Id = x.FatherId!.Value,
                                            FamilyTitle = x.Title,
                                            Mobile = x.Father.Mobile,
                                            TenantId = x.TenantId
                                        }).SingleOrDefaultAsync(ct);
        if (father != null)
        {
            if (!father.Mobile.IsValidMobile())
                return null;
        }

        return father;
    }

    private const int MaxAttempts = 5;

    /// <summary>Counts a failed attempt in a fresh scope; cancels the row after <see cref="MaxAttempts"/>.</summary>
    private async Task RecordFailureAsync(long notificationScheduleId, Exception ex)
    {
        try
        {
            using var scope = _sp.CreateScope();
            var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
            var row = await uow.NotificationSchedules
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == notificationScheduleId, CancellationToken.None);
            if (row == null)
                return;

            row.FailCount++;
            var error = $"{ex.GetType().Name}: {ex.Message}";
            row.LastError = error.Length > 1000 ? error[..1000] : error;
            if (row.FailCount >= MaxAttempts)
            {
                row.Canceled = true;
                row.CanceledById = SeedConstants.AdminId;
                row.CanceledTime = DateTime.Now;
                row.CancelDesc = $"ارسال پس از {MaxAttempts} تلاش ناموفق متوقف شد";
                _logger.LogWarning("Notification schedule {NotificationScheduleId} cancelled after {Attempts} failed attempts",
                    notificationScheduleId, row.FailCount);
            }
            await uow.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception recordEx)
        {
            _logger.LogError(recordEx, "Could not record the failure of notification schedule {NotificationScheduleId}",
                notificationScheduleId);
        }
    }

    private async Task SetSentAsync(NotificationSchedule n, CancellationToken ct)
    {
        n.SentAt = DateTime.Now;
        await _uow.SaveChangesAsync(ct);
    }
    private async Task SetCanceledAsync(
        NotificationSchedule n,
        string desc,
        CancellationToken ct)
    {
        n.Canceled = true;
        n.CanceledById = SeedConstants.AdminId;
        n.CanceledTime = DateTime.Now;
        n.CancelDesc = desc;
        await _uow.SaveChangesAsync(ct);
    }

    private async Task<int> SendNotificationsAsync(
        long? templateId,
        string text,
        CancellationToken ct,
        long notificationScheduleId,
        long createdById,
        long? projectId = null,
        long? invoiceId = null,
        long? scheduleId = null,
        params PersonForSendSMS[] persons)
    {
        int counter = 0;
        foreach (var person in persons)
        {
            // INFRA-06: at most once per (schedule row, person) — a re-run after a crash between the SMS and SentAt, or a
            // second instance, must not send again (the per-tick instance lock serializes runs, so this check cannot race).
            var alreadyCreated = await _uow.Notifications
                .IgnoreQueryFilters()
                .AnyAsync(x => x.NotificationScheduleId == notificationScheduleId && x.PersonId == person.Id, ct);
            if (alreadyCreated)
                continue;

            var values = new Dictionary<NotificationPlaceholder, string>
            {
                [NotificationPlaceholder.FamilyTitle] = person.FamilyTitle,
                [NotificationPlaceholder.PersonTitle] = person.PersonTitle,
            };

            // Rendered per person (the template was overwritten, so the second parent got the first one's text).
            var rendered = _renderer.Render(text, values);

            var notif = Notification.Full
            (
                person.TenantId,
                person.Mobile,
                rendered,
                person.Id,
                templateId,
                createdById,
                projectId,
                notificationScheduleId,
                invoiceId,
                scheduleId
            );
            _uow.Notifications.Add(notif);

            var notifSaveRes = await _uow.SaveChangesAsync(ct);
            if (notifSaveRes.ErrorType == ErrorType.Conflict)
                continue; // created concurrently by another run — already handled
            if (notifSaveRes.IsFailure)
                // INFRA-06: was "return 0" and the row was still marked sent — the notification was silently lost.
                throw new InvalidOperationException($"Notification for schedule row {notificationScheduleId} was not saved: {notifSaveRes.Message}");

            var sendSMSRes = await _sms.SendSmsAsync(person.TenantId, person.Mobile, rendered, ct);
            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notif.SetSuccess(data.MessageId, data.Cost);
            }
            else
            {
                notif.SetFailed(sendSMSRes.Message);
            }
            await _uow.SaveChangesAsync(default); //not cancelable

            counter++;
        }

        return counter;
    }
}
#endif
