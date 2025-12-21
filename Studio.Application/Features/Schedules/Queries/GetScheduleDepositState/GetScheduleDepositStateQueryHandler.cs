using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public class GetScheduleDepositStateQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetScheduleDepositStateQuery, Result<GetScheduleDepositStateDto>>
{
    public async Task<Result<GetScheduleDepositStateDto>> Handle(GetScheduleDepositStateQuery request, CancellationToken ct)
    {
        var transaction = await uow.Transactions
            .Where(x => x.PayRegard == PayRegards.ScheduleDeposit)
            .Where(x => x.ScheduleId == request.Id)
            .Select(x => new
            {
                x.CreationTime,
                Amount = x.BesPrice
            }).FirstOrDefaultAsync(ct);

        if (transaction != null)
        {
            var sms = new GetScheduleDepositStateDto
            (
                transaction.CreationTime.ToShamsi(),
                transaction.CreationTime.TimeOfDay.ToTime(),
                (long)transaction.Amount
            );
            return Result<GetScheduleDepositStateDto>.Ok(sms);
        }

        var now = DateTime.Now;

        var shortUrl = await uow.ShortUrls
            .Include(x => x.CreatedBy)
            .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
            .Where(x => x.TypeEntityId == request.Id)
            .Where(x => x.IsActive)
            .Where(x => x.ExpiresAt != null && x.ExpiresAt > now)
            .OrderByDescending(x => x.CreationTime)
            .Select(x => new
            {
                x.CreationTime,
                CreatedBy = $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}"
            }).FirstOrDefaultAsync(ct);

        if (shortUrl != null)
        {
            var sms = new GetScheduleDepositStateDto
                (
                    shortUrl.CreationTime.ToShamsi(),
                    shortUrl.CreationTime.TimeOfDay.ToTime(),
                    shortUrl.CreatedBy
                );
            return Result<GetScheduleDepositStateDto>.Ok(sms);
        }
        return Result<GetScheduleDepositStateDto>.Ok(GetScheduleDepositStateDto.Empty);
    }
}