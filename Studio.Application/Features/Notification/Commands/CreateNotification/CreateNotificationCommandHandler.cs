using Studio.Application.Features.Families.Services;

namespace Studio.Application.Features.Notification.Commands.CreateNotification;

/// <summary>
/// Bulk SMS to families (APP-401). Until sending moves to a background outbox (MAJ-02) it runs in the request, so it is
/// bounded (validator) and, once started, it is not cut off by a client abort: every recipient ends up sent or failed
/// (an aborted loop left rows "not sent" that were never retried, and a resubmit sent duplicates). The response reports
/// what actually happened instead of "added to the queue".
/// </summary>
public class CreateNotificationCommandHandler(
ISendNotificationService sendNotificationService)
: IRequestHandler<CreateNotificationCommand, Result>
{
    public const int MaxFamilies = 200;
    public const int MaxTextLength = 1000;

    public async Task<Result> Handle(
        CreateNotificationCommand request,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var res = await sendNotificationService.SendAllAsync(
            request.FamilyIds.Distinct().ToArray(),
            request.SendToMother,
            request.SendToFather,
            request.Text,
            0,
            null,
            null,
            CancellationToken.None);

        if (!res.Success)
        {
            return Result<List<Result>>.Failed(res.Message);
        }

        var sent = res.Data.Count(x => x.Success);
        if (sent == 0)
        {
            return Result<List<Result>>.Failed(string.Join(" ", res.Data.Select(x => x.Message)));
        }

        var messages = new List<Result> { new() { Message = $"پیام برای {sent} از {res.Data.Length} گیرنده ارسال شد." } };
        messages.AddRange(res.Data.Where(x => !x.Success));
        return Result<List<Result>>.Ok(messages);
    }
}
