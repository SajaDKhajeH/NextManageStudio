using Studio.Application.Features.Families.Services;

namespace Studio.Application.Features.Notification.Commands.CreateNotification;

public class CreateNotificationCommandHandler(
ISendNotificationService sendNotificationService)
: IRequestHandler<CreateNotificationCommand, Result>
{

    public async Task<Result> Handle(
        CreateNotificationCommand request,
        CancellationToken ct)
    {
        string text = request.Text;

        var res = await sendNotificationService.SendAllAsync(
            request.FamilyIds,
            request.SendToMother,
            request.SendToFather,
            text,
            0,
            null,
            null,
            ct);

        if (res.Success)
        {
            return Result<List<Result>>.Ok(new List<Result>()
            {
                new Result
                {
                    Message = "پیام ها به صف ارسال اضافه شدند.",
                }
            });
        }
        else
        {
            return Result<List<Result>>.Failed(res.Message);
        }
    }
}