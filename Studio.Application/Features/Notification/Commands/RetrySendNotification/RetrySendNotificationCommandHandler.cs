using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Notification.Commands.RetrySendNotification;

public class RetrySendNotificationCommandHandler(
    ISmsSender smsSender,
    IStudioUnitOfWork uow)
: IRequestHandler<RetrySendNotificationCommand, Result<List<Result>>>
{

    public async Task<Result<List<Result>>> Handle(
        RetrySendNotificationCommand request,
        CancellationToken ct)
    {
        var notifications = await uow.Notifications
            .Where(x => x.FailedTime != null)
            .Where(x => request.Ids.Contains(x.Id))
            .ToListAsync(ct);

        List<Result> errors = new();

        foreach (var notification in notifications)
        {
            Result res = new();

            var sendSMSRes = await smsSender.SendSmsAsync(
                notification.TenantId,
                notification.Mobile,
                notification.Text,
                ct);

            if (sendSMSRes.Success)
            {
                var data = sendSMSRes.Data;
                notification.SentTime = DateTime.Now;
                notification.SuccessId = data.MessageId;
                notification.Cost = data.Cost;
                notification.FailedTime = null;
                res.Success = true;
            }
            else
            {
                notification.FailedTime = DateTime.Now;
                notification.FailedText = sendSMSRes.Message;
                res = new Result() { Success = false, Message = $"عدم ارسال برای خانواده {notification.Mobile} به علت: {sendSMSRes.Message}" };
            }
            await uow.SaveChangesAsync(ct);

            errors.Add(res);
        }

        return Result<List<Result>>.Ok(errors);

    }
}