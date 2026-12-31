using Studio.Application.Common.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Flows;
using Studio.Application.Features.NotificationTemplates;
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
using S = Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedulePreview.NotificationSchedulePreviewStatus;

namespace Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedulePreview;

/// <summary>
/// Dry run of <c>MinutelySmsSenderWorker</c> / <see cref="ScheduleNotificationDelivery"/> for one queue row: the same
/// eligibility checks and recipient rules, evaluated on the current data, with no writes and no SMS.
/// Keep in sync with those two classes when their rules change.
/// </summary>
public class GetNotificationSchedulePreviewQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    IScheduleNotifications schedules,
    INotificationTemplateRenderer renderer,
    FlowSmsDelivery flowSms
) : IRequestHandler<GetNotificationSchedulePreviewQuery, Result<NotificationSchedulePreviewDto>>
{
    private const string Father = "پدر";
    private const string Mother = "مادر";
    private const string Staff = "عوامل پروژه";

    public async Task<Result<NotificationSchedulePreviewDto>> Handle(GetNotificationSchedulePreviewQuery request, CancellationToken ct)
    {
        var result = await BuildAsync(request, ct);
        if (result.Success && result.Data.Status == S.WillSend)
        {
            // Same rule as SendNotificationScheduleNowCommandHandler: appointment reminders are re-timed by delivery.
            result.Data.CanSendNow = !(result.Data.EntityName == nameof(Schedule) && result.Data.TemplateKey == ScheduleReminder.ScheduleReminderKey);

            if (result.Data.CanSendNow)
            {
                result.Data.CanSendNow = result.Data.SendAt > DateTime.Now;
            }
        }

        return result;
    }

    private async Task<Result<NotificationSchedulePreviewDto>> BuildAsync(GetNotificationSchedulePreviewQuery request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var n = await uow.NotificationSchedules.IgnoreQueryFilters().AsNoTracking()
            .Include(x => x.Template)
            .SingleOrDefaultAsync(x => x.Id == request.Id && x.TenantId == tenantId && !x.Deleted, ct);
        if (n == null)
            return Result<NotificationSchedulePreviewDto>.NotFound("پیامکی با این شناسه یافت نشد!");

        var dto = new NotificationSchedulePreviewDto
        {
            Id = n.Id,
            Title = n.TemplateKey != null ? ScheduleMessageCatalog.TitleOf(n.TemplateKey) : n.Template?.Title,
            EntityName = n.EntityName,
            TemplateKey = n.TemplateKey ?? n.Template?.Key,
            SendAtDate = Format(n.SendAt),
            EstimatedSendDate = Format(EstimateDelivery(n.SendAt))
        };

        if (n.SentAt != null)
            return Done(dto, S.NothingToSend, "این پیامک قبلاً پردازش شده است.");
        if (n.Canceled)
            return Done(dto, S.Canceled, string.IsNullOrEmpty(n.CancelDesc) ? "این پیامک لغو شده است." : n.CancelDesc);
        if (n.EntityName == nameof(ProjectTime) && !n.OperationId.HasValue)
            return Done(dto, S.Held, "این ردیف نیاز به بررسی داده دارد و ارسال نمی‌شود.");

        // SMS of a flow: text and people come from the flow itself.
        if (n.FlowActionId.HasValue)
            return await FlowAsync(n, dto, ct);

        // Appointment messages have no global template: their key and the photo topic's settings decide.
        if (n.EntityName == nameof(Schedule))
        {
            if (n.TemplateKey == ScheduleMessageCatalog.DepositLinkKind || ScheduleNotificationPlan.BroadcastKeys.Contains(n.TemplateKey))
                return await ScheduleBroadcastAsync(n, n.TemplateKey, dto, ct);
            if (ScheduleNotificationPlan.DepositKeys.Contains(n.TemplateKey))
                return await ScheduleDepositAsync(n, n.TemplateKey, dto, ct);
            return Done(dto, S.WillCancel, "نوع پیام این نوبت معتبر نیست.");
        }

        var template = await uow.NotificationTemplates.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == n.TemplateId && x.TenantId == tenantId && !x.Deleted, ct);
        if (template == null)
            return Done(dto, S.WillCancel, "قالب این پیامک حذف شده است.");

        if (n.EntityName == nameof(Invoice) && template.Key == NotificationTemplateKeys.InvoiceUrl)
            return await InvoiceAsync(n, template, dto, ct);
        if (n.EntityName == nameof(ProjectTime))
            return await ProjectTimeAsync(n, template, dto, ct);
        if (n.EntityName == nameof(Project))
            return await ProjectAsync(n, template, dto, ct);

        return Done(dto, S.NothingToSend, "برای این نوع پیامک گیرنده‌ای تعیین نمی‌شود.");
    }

    /// <summary>Mirrors <see cref="ScheduleNotificationDelivery.ProcessAsync"/>.</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> ScheduleBroadcastAsync(
        NotificationSchedule n, string key, NotificationSchedulePreviewDto dto, CancellationToken ct)
    {
        var schedule = (await schedules.CaptureSchedulesAsync([n.EntityId], ct)).SingleOrDefault(x => x.TenantId == n.TenantId);
        if (schedule?.IsActive != true)
            return Done(dto, S.WillCancel, "نوبت یا قالب دیگر معتبر نیست.");
        var isPayLink = key == ScheduleMessageCatalog.DepositLinkKind;
        var template = isPayLink ? null : await uow.ResolveScheduleMessageAsync(key, schedule.ScheduleId, true, ct);
        if (!isPayLink && template == null)
            return Done(dto, S.WillCancel, "ارسال پیام برای موضوع این نوبت غیرفعال است.");
        var eventTime = ScheduleNotificationPlan.EventTime(schedule);
        if ((key is ScheduleReminder.ScheduleReminderKey or ScheduleNotify.AfterReservScheduleKey) && eventTime <= DateTime.Now)
            return Done(dto, S.WillCancel, "زمان نوبت گذشته است.");
        if (key == ScheduleReminder.ScheduleReminderKey && schedule.State != ScheduleBookingState.Confirmed
            || key == ScheduleReminder.ScheduleFinalizedKey && schedule.DepositBalance <= 0)
            return Done(dto, S.WillCancel, "وضعیت نوبت تغییر کرده است.");
        if (key == ScheduleNotify.AfterReservScheduleKey && !schedule.RequiresDeposit)
            return Done(dto, S.WillCancel, "برای این نوبت پرداخت بیعانه الزامی نیست.");
        if (key == ScheduleReminder.ScheduleReminderKey)
        {
            // The worker re-times reminders from the current appointment time before sending.
            dto.EstimatedSendDate = Format(EstimateDelivery(NotificationSchedule.ReminderTime(eventTime, template!.SendHoursToEvent)));
        }
        if (isPayLink)
        {
            var now = DateTime.Now;
            if (!n.PersonId.HasValue || schedule.DepositBalance > 0 || string.IsNullOrWhiteSpace(n.CustomTemplateText)
                || !await uow.ShortUrls.AsNoTracking().AnyAsync(x => x.TenantId == n.TenantId
                    && x.ShortUrlType == ShortUrlTypes.ScheduleDeposit && x.TypeEntityId == schedule.ScheduleId
                    && x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > now)
                    && n.CustomTemplateText.Contains(x.Token), ct))
                return Done(dto, S.WillCancel, "لینک پرداخت بیعانه دیگر معتبر نیست.");
        }
        var family = await uow.Families.AsNoTracking().Where(x => x.Id == schedule.FamilyId && x.TenantId == n.TenantId)
            .Select(x => new
            {
                x.Title,
                x.FatherId,
                FatherTitle = x.Father.FirstName + " " + x.Father.LastName,
                FatherMobile = x.Father.Mobile,
                FatherTenant = (int?)x.Father.TenantId,
                x.MotherId,
                MotherTitle = x.Mother.FirstName + " " + x.Mother.LastName,
                MotherMobile = x.Mother.Mobile,
                MotherTenant = (int?)x.Mother.TenantId
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return Done(dto, S.WillCancel, "خانواده یافت نشد.");

        var text = isPayLink ? n.CustomTemplateText
            : ScheduleNotify.GenerateTextForReserv(template!.TemplateText, schedule.TopicTitle, family.Title,
                schedule.Date, schedule.Time.HasValue ? schedule.Time.Value.ToTime() : "نامشخص",
                await CustomerPanelLink.ForAsync(uow, n.TenantId, template.TemplateText, ct));
        var parents = ParentRecipientResolver.Resolve(isPayLink || template!.SendToFather, isPayLink || template!.SendToMother,
            new ParentRecipientResolver.Parent(family.FatherId, family.FatherMobile, family.FatherTenant == n.TenantId),
            new ParentRecipientResolver.Parent(family.MotherId, family.MotherMobile, family.MotherTenant == n.TenantId));
        var candidates = parents.Select(p =>
        {
            var isFather = p.PersonId == family.FatherId;
            return (Id: p.PersonId.Value, Title: isFather ? family.FatherTitle : family.MotherTitle,
                Relation: isFather ? Father : Mother, Mobile: p.Mobile);
        }).ToList();
        foreach (var c in candidates.Where(x => !n.PersonId.HasValue || n.PersonId == x.Id))
            dto.Recipients.Add(new NotificationSchedulePreviewRecipientDto
            { PersonTitle = c.Title.Trim(), Relation = c.Relation, Mobile = c.Mobile, Text = text });
        return await FinishAsync(n, dto, [.. candidates.Where(x => !n.PersonId.HasValue || n.PersonId == x.Id).Select(x => x.Id)], ct);
    }

    /// <summary>Mirrors the worker's Schedule branch (deposit reminder / expiry).</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> ScheduleDepositAsync(
        NotificationSchedule n, string key, NotificationSchedulePreviewDto dto, CancellationToken ct)
    {
        var schedule = await uow.Schedules.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == n.EntityId && x.TenantId == n.TenantId)
            .Select(x => new
            {
                x.Id,
                x.Deleted,
                x.IsCanceled,
                x.FamilyId,
                FamilyDeleted = (bool?)x.Family.Deleted,
                FamilyTenant = (int?)x.Family.TenantId,
                x.Family.FatherId,
                x.Family.MotherId
            })
            .SingleOrDefaultAsync(ct);
        if (schedule == null)
            return Done(dto, S.WillCancel, "نوبت یافت نشد.");
        if (schedule.Deleted)
            return Done(dto, S.WillCancel, "نوبت حذف شده است.");
        if (schedule.IsCanceled)
            return Done(dto, S.WillCancel, "نوبت لغو شده است.");

        var template = await uow.ResolveScheduleMessageAsync(key, schedule.Id, false, ct);
        if (template == null)
            return Done(dto, S.WillCancel, "نوع پیام این نوبت معتبر نیست.");
        {
            if (schedule.FamilyDeleted != false || schedule.FamilyTenant != n.TenantId || !n.PersonId.HasValue
                || schedule.FatherId != n.PersonId && schedule.MotherId != n.PersonId)
                return Done(dto, S.WillCancel, "گیرنده برای این نوبت معتبر نیست.");
        }

        var isReminder = key == NotificationTemplateKeys.DepositPaymentReminder;
        var isExpiry = key == NotificationTemplateKeys.DepositPaymentExpired;
        if (!isReminder && !isExpiry)
            return Done(dto, S.NothingToSend, "برای این نوع پیامک نوبت گیرنده‌ای تعیین نمی‌شود.");

        var depositBalance = await uow.Transactions.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == n.TenantId && x.PayRegard == PayRegards.ScheduleDeposit && x.ScheduleId == schedule.Id && !x.Deleted)
            .SumAsync(x => (decimal?)x.BesPrice, ct) ?? 0;
        if (depositBalance > 0)
            return Done(dto, S.WillCancel, "بیعانه برای این نوبت قبلاً پرداخت شده است.");
        if (isReminder)
        {
            var now = DateTime.Now;
            var hasLink = await uow.ShortUrls.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(x => x.TenantId == n.TenantId && x.ShortUrlType == ShortUrlTypes.ScheduleDeposit
                    && x.TypeEntityId == schedule.Id && x.IsActive && x.ExpiresAt != null && x.ExpiresAt > now, ct);
            if (!hasLink)
                return Done(dto, S.WillCancel, "لینک پرداخت معتبری برای پرداخت بیعانه نوبت وجود ندارد.");
        }
        else
        {
            if (!await ScheduleDepositDeliveryPolicy.CanExpireAsync(uow, n, ct))
                return Done(dto, S.WillCancel, "لینک پرداخت این عملیات به گیرنده تحویل نشده است.");
            dto.Reason = "در زمان ارسال، نوبت به علت عدم پرداخت بیعانه به‌صورت خودکار لغو می‌شود.";
        }

        var text = string.IsNullOrEmpty(n.CustomTemplateText) ? template.TemplateText : n.CustomTemplateText;
        var parents = await ParentsAsync(schedule.FamilyId, ct);
        var ids = new List<long>();
        // Deposit messages go only to the person the row was queued for.
        foreach (var p in parents.Where(p => n.PersonId == p.Id))
        {
            dto.Recipients.Add(Recipient(p, Render(text, p.FamilyTitle, null)));
            ids.Add(p.Id);
        }
        return await FinishAsync(n, dto, ids, ct);
    }

    /// <summary>Mirrors the worker's Invoice branch.</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> InvoiceAsync(
        NotificationSchedule n, NotificationTemplate template, NotificationSchedulePreviewDto dto, CancellationToken ct)
    {
        var invoice = await uow.Invoices.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == template.TenantId && x.Id == n.EntityId)
            .Select(x => new { x.Deleted, x.FamilyId })
            .SingleOrDefaultAsync(ct);
        if (invoice == null)
            return Done(dto, S.WillCancel, "فاکتور یافت نشد.");
        if (invoice.Deleted)
            return Done(dto, S.WillCancel, "فاکتور حذف شده است.");

        var contacts = await FamilyContactsAsync(invoice.FamilyId, ct);
        IReadOnlyList<ParentRecipientResolver.Parent> parents = [];
        if (contacts != null)
            parents = ParentRecipientResolver.Resolve(template.SendToFather, template.SendToMother,
                new ParentRecipientResolver.Parent(contacts.FatherId, contacts.FatherMobile),
                new ParentRecipientResolver.Parent(contacts.MotherId, contacts.MotherMobile));
        var ids = new List<long>();
        foreach (var parent in parents)
        {
            var isFather = parent.PersonId == contacts!.FatherId;
            var p = new Parent(parent.PersonId.Value, (isFather ? contacts.FatherTitle : contacts.MotherTitle).Trim(),
                isFather ? Father : Mother, parent.Mobile, contacts.Title);
            dto.Recipients.Add(Recipient(p, Render(template.TemplateText, p.FamilyTitle, null)));
            ids.Add(p.Id);
        }
        return await FinishAsync(n, dto, ids, ct);
    }

    /// <summary>Mirrors the worker's ProjectTime branch (per-time staff reminder from ProjectNotifications).</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> ProjectTimeAsync(
        NotificationSchedule n, NotificationTemplate template, NotificationSchedulePreviewDto dto, CancellationToken ct)
    {
        if (!template.Active || template.Key != NotificationTemplateKeys.ProjectBeneficiaryReminder)
            return Done(dto, S.WillCancel, "پیام یادآوری عوامل پروژه غیرفعال است.");
        var (plan, cancelReason) = await ProjectTimeBeneficiaries.ResolveAsync(uow, n.TenantId, n.EntityId, template.TemplateText, ct);
        if (plan == null)
            return Done(dto, S.WillCancel, cancelReason + ".");
        foreach (var p in plan.Persons)
            dto.Recipients.Add(new NotificationSchedulePreviewRecipientDto
            {
                PersonTitle = p.PersonTitle?.Trim(), Relation = Staff, Mobile = p.Mobile,
                Text = Render(plan.Text, p.FamilyTitle, p.PersonTitle?.Trim())
            });
        return await FinishAsync(n, dto, [.. plan.Persons.Select(x => x.Id)], ct);
    }

    /// <summary>The SMS of a flow, exactly as the worker would send it now.</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> FlowAsync(NotificationSchedule n, NotificationSchedulePreviewDto dto, CancellationToken ct)
    {
        var (plan, cancelReason) = await flowSms.ResolveAsync(n, ct);
        if (plan == null)
            return Done(dto, S.WillCancel, cancelReason + ".");
        dto.Title = $"روند «{plan.FlowTitle}»";
        foreach (var p in plan.People)
            dto.Recipients.Add(new NotificationSchedulePreviewRecipientDto
            {
                PersonTitle = p.Name, Relation = p.Role, Mobile = p.Person.Mobile, Text = Render(plan.Text, p.Person.FamilyTitle, null)
            });
        return await FinishAsync(n, dto, [.. plan.People.Select(x => x.Person.Id)], ct);
    }

    /// <summary>Mirrors the worker's Project branch (project staff reminders).</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> ProjectAsync(
        NotificationSchedule n, NotificationTemplate template, NotificationSchedulePreviewDto dto, CancellationToken ct)
    {
        if (!template.Active)
            return Done(dto, S.WillCancel, "پیام پیش‌فرض غیرفعال است.");
        if (template.Key is not (NotificationTemplateKeys.ProjectBeneficiaryReminder or NotificationTemplateKeys.ProjectBeneficiaryCreateProject))
            return Done(dto, S.NothingToSend, "برای این نوع پیامک پروژه گیرنده‌ای تعیین نمی‌شود.");

        var project = await uow.Projects.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == n.EntityId && x.TenantId == n.TenantId)
            .Select(x => new { x.Id, x.Deleted, x.FamilyId, TypeIds = x.ProjectProjectTypes.Select(y => y.ProjectTypeId).ToList() })
            .SingleOrDefaultAsync(ct);
        if (project == null)
            return Done(dto, S.WillCancel, "پروژه یافت نشد.");
        if (project.Deleted)
            return Done(dto, S.WillCancel, "پروژه حذف شده است.");

        var times = await uow.ProjectTimes.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.ProjectId == project.Id && x.StaffsActive)
            .Select(x => new
            {
                StaffIds = x.Staffs.Select(s => s.StaffUserRoleId).ToList(),
                x.Date,
                x.Time,
                LocationTitle = x.Location.Title,
                HallTitle = x.Hall.Title
            }).ToListAsync(ct);
        var family = await uow.Families.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == project.FamilyId)
            .Select(x => new
            {
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return Done(dto, S.WillCancel, "خانواده پروژه یافت نشد.");

        var staffIds = times.SelectMany(x => x.StaffIds).Distinct().ToList();
        var staff = await uow.UserRoles.IgnoreQueryFilters().AsNoTracking()
            .Where(x => staffIds.Contains(x.Id))
            .Select(x => new { x.Id, PersonId = x.UserId, x.User.Mobile, Title = x.User.FirstName + " " + x.User.LastName })
            .ToListAsync(ct);
        var projectType = string.Join(",", await uow.Items.IgnoreQueryFilters().AsNoTracking()
            .Where(x => project.TypeIds.Contains(x.Id)).Select(x => x.Title).ToListAsync(ct));

        var ids = new List<long>();
        foreach (var time in times)
        {
            var text = ProjectBeneficiaries.GenerateText(template.TemplateText, family.Title, time.Date, time.Time.ToTime(),
                time.LocationTitle, time.HallTitle, projectType, NotificationTemplateKeyWords.PersonTitle,
                family.FatherMobile, family.MotherMobile);
            foreach (var s in staff.Where(x => time.StaffIds.Contains(x.Id) && x.Mobile.IsValidMobile()).DistinctBy(x => x.PersonId))
            {
                dto.Recipients.Add(new NotificationSchedulePreviewRecipientDto
                {
                    PersonTitle = s.Title.Trim(),
                    Relation = Staff,
                    Mobile = s.Mobile,
                    Text = Render(text, family.Title, s.Title.Trim())
                });
                ids.Add(s.PersonId);
            }
        }
        return await FinishAsync(n, dto, ids, ct);
    }

    private sealed record Parent(long Id, string Title, string Relation, string Mobile, string FamilyTitle);

    private sealed record FamilyContacts(long? FatherId, string FatherTitle, string FatherMobile,
        long? MotherId, string MotherTitle, string MotherMobile, string Title);

    /// <summary>Both parents as read for the invoice branch, before the father/mother policy picks recipients.</summary>
    private async Task<FamilyContacts> FamilyContactsAsync(long familyId, CancellationToken ct)
    {
        var f = await uow.Families.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == familyId)
            .Select(x => new
            {
                x.Title,
                x.FatherId,
                FatherTitle = x.Father == null ? "" : x.Father.FirstName + " " + x.Father.LastName,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                x.MotherId,
                MotherTitle = x.Mother == null ? "" : x.Mother.FirstName + " " + x.Mother.LastName,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        return f == null ? null
            : new FamilyContacts(f.FatherId, f.FatherTitle, f.FatherMobile, f.MotherId, f.MotherTitle, f.MotherMobile, f.Title);
    }

    /// <summary>Father/mother with a valid mobile, as the worker's GetFatherAsync/GetMotherAsync return them.</summary>
    private async Task<List<Parent>> ParentsAsync(long familyId, CancellationToken ct)
    {
        var f = await uow.Families.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == familyId)
            .Select(x => new
            {
                x.Title,
                x.FatherId,
                FatherTitle = x.Father.FirstName + " " + x.Father.LastName,
                FatherMobile = x.Father.Mobile,
                x.MotherId,
                MotherTitle = x.Mother.FirstName + " " + x.Mother.LastName,
                MotherMobile = x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        var result = new List<Parent>();
        if (f == null)
            return result;
        if (f.FatherId.HasValue && f.FatherMobile.IsValidMobile())
            result.Add(new Parent(f.FatherId.Value, f.FatherTitle.Trim(), Father, f.FatherMobile, f.Title));
        if (f.MotherId.HasValue && f.MotherMobile.IsValidMobile())
            result.Add(new Parent(f.MotherId.Value, f.MotherTitle.Trim(), Mother, f.MotherMobile, f.Title));
        return result;
    }

    private static NotificationSchedulePreviewRecipientDto Recipient(Parent p, string text)
        => new() { PersonTitle = p.Title, Relation = p.Relation, Mobile = p.Mobile, Text = text };

    /// <summary>Same placeholder values the worker passes to the renderer.</summary>
    private string Render(string text, string familyTitle, string personTitle)
        => renderer.Render(text, new Dictionary<NotificationPlaceholder, string>
        {
            [NotificationPlaceholder.FamilyTitle] = familyTitle,
            [NotificationPlaceholder.PersonTitle] = personTitle
        });

    /// <summary>Flags recipients that already have a notification for this row (the worker skips them) and sets the status.</summary>
    private async Task<Result<NotificationSchedulePreviewDto>> FinishAsync(
        NotificationSchedule n, NotificationSchedulePreviewDto dto, List<long> personIds, CancellationToken ct)
    {
        var sent = await uow.Notifications.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == n.TenantId && x.NotificationScheduleId == n.Id && x.PersonId != null && personIds.Contains(x.PersonId.Value))
            .Select(x => x.PersonId.Value).Distinct().ToListAsync(ct);
        for (var i = 0; i < dto.Recipients.Count && i < personIds.Count; i++)
            dto.Recipients[i].AlreadySent = sent.Contains(personIds[i]);

        dto.Status = dto.Recipients.Any(x => !x.AlreadySent) ? S.WillSend : S.NothingToSend;
        if (dto.Status == S.NothingToSend)
            dto.Reason ??= dto.Recipients.Count == 0
                ? "با اطلاعات فعلی، گیرنده‌ای با شماره موبایل معتبر وجود ندارد."
                : "این پیامک قبلاً برای همه گیرندگان ارسال شده است.";
        return Result<NotificationSchedulePreviewDto>.Ok(dto);
    }

    private static Result<NotificationSchedulePreviewDto> Done(NotificationSchedulePreviewDto dto, string status, string reason)
    {
        dto.Status = status;
        dto.Reason = reason;
        if (status != S.WillSend)
            dto.EstimatedSendDate = null;
        return Result<NotificationSchedulePreviewDto>.Ok(dto);
    }

    /// <summary>
    /// The worker only runs between 09:00 and 21:59 (<c>NotificationConfig.IsValidTimeForSendNotification</c>)
    /// and picks up due rows about once a minute.
    /// </summary>
    private static DateTime EstimateDelivery(DateTime sendAt)
    {
        var t = sendAt < DateTime.Now ? DateTime.Now : sendAt;
        if (t.Hour < 9)
            return t.Date.AddHours(9);
        if (t.Hour >= 22)
            return t.Date.AddDays(1).AddHours(9);
        return t;
    }

    private static string Format(DateTime value)
        => value.ToShamsi() + (value.TimeOfDay == TimeSpan.Zero ? "" : "-" + value.TimeOfDay.ToTime());
}
