namespace Studio.Application.Features.NotificationSchedules.Commands.DeleteNotificationSchedule;


public class DeleteNotificationScheduleCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteNotificationScheduleCommand, Result>
{
    public async Task<Result> Handle(DeleteNotificationScheduleCommand request, CancellationToken ct)
    {
        var notificationSchedule = await uow.NotificationSchedules.FindAsync(request.Id, ct);
        if (notificationSchedule == null)
        {
            return Result.Failed("پیامی با این شناسه یافت نشد!");
        }
        
        uow.NotificationSchedules.Remove(notificationSchedule);
        return await uow.SaveChangesAsync(ct);
    }
}
