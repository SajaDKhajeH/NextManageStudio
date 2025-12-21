using Studio.Domain.Enums;

namespace Studio.Application.Features.Schedules.Commands.CancelScheduleDepositNotif;

public class CancelScheduleDepositNotifCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CancelScheduleDepositNotifCommand, Result>
{
    public async Task<Result> Handle(CancelScheduleDepositNotifCommand request, CancellationToken ct)
    {
        var schedule = await uow.Schedules
                .Where(x => x.Id == request.Id)
                .Select(x => new
                {
                    x.IsCanceled
                }).SingleOrDefaultAsync(ct);

        if (schedule == null)
        {
            return Result.Failed("نوبتی با این شناسه یافت نشد");
        }

        if (schedule.IsCanceled)
        {
            return Result.Failed("این نوبت قبلاً لغو شده");
        }

        var now = DateTime.Now;

        var urls = await uow.ShortUrls
                     .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
                     .Where(x => x.TypeEntityId == request.Id)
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
            return await uow.SaveChangesAsync(ct);
        }
        else
        {
            return Result.Failed("پیامک بیعانه ای برای لغو شدن یافت نشد!");
        }
    }
}