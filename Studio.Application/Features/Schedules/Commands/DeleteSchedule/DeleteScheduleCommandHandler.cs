using Studio.Domain.Entities;

namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

public class DeleteScheduleCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteScheduleCommand, Result<DeleteCommandDto>>
{
    public async Task<Result<DeleteCommandDto>> Handle(DeleteScheduleCommand request, CancellationToken ct)
    {
        var schedule = await uow.Schedules.FindAsync(request.Id, ct);

        if (schedule == null)
        {
            return Result<DeleteCommandDto>.Failed("Schedule not found.");
        }
        bool sendSmsCancel = false;
        //if (request.IsConfirmedSendNotif == null)
        //{
        //    bool sendSmsAfterCancel = await uow.NotificationTemplates.AnyAsync(x => x.Key == CancelSchedule.CancelScheduleKey && x.Active);
        //    if (sendSmsAfterCancel)
        //    {
        //        return Result<DeleteCommandDto>.Ok(new DeleteCommandDto(IsConfirmationNeeded: true));
        //    }
        //}
        sendSmsCancel = request.IsConfirmedSendNotif ?? false;

        uow.Schedules.Remove(schedule);

        //if (sendSmsCancel)
        //{
        //    var notifySetting = await uow.NotificationTemplates.SingleAsync(x => x.Key == CancelSchedule.CancelScheduleKey);
        //    var family = await uow.Families
        //        .Where(x => x.Id == schedule.FamilyId)
        //        .Select(x => new
        //        {
        //            x.FatherId,
        //            x.MotherId,
        //            x.Title
        //        }).SingleAsync();

        //    var text = CancelSchedule.GenerateText(notifySetting.TemplateText,
        //                family.Title,
        //                schedule.Date,
        //                schedule.Time.ToTime());
        //    var notification = new Notification
        //    {
        //        Text = text,
        //        SentAt = DateTime.UtcNow,
        //        IsSms = true,
        //        IsEmail = false
        //    };

        //    if (notifySetting.SendToFather && family.FatherId.HasValue)
        //    {
        //        var fatherNotif = notification.Clone();
        //        fatherNotif.PersonId = family.FatherId.Value;
        //        uow.Notifications.Add(fatherNotif);
        //    }
        //    if (notifySetting.SendToMother && family.MotherId.HasValue)
        //    {
        //        var motherNotif = notification.Clone();
        //        motherNotif.PersonId = family.MotherId.Value;
        //        uow.Notifications.Add(motherNotif);
        //    }
        //}

        var reminderNotif = await uow.NotificationSchedules
            .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == request.Id)
            .SingleOrDefaultAsync(ct);

        if (reminderNotif != null)
        {
            uow.NotificationSchedules.Remove(reminderNotif);
        }

        var result = await uow.SaveChangesAsync(ct);
        return Result<DeleteCommandDto>.Ok(new DeleteCommandDto(IsConfirmationNeeded: false));
    }
}
