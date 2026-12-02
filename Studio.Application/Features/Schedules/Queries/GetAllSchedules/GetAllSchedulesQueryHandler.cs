using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class GetAllSchedulesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSchedulesQuery, List<SchedulesViewModel>>
{
    public async Task<List<SchedulesViewModel>> Handle(GetAllSchedulesQuery request, CancellationToken ct)
    {

        List<Domain.Entities.Schedule> schedules;
        if ((request.Id ?? 0) == 0)
        {
            var today = request.Date.Value.Date;
            schedules = await uow.Schedules
                                .Include(x => x.Family)
                                .Include(x => x.PhotoTopic)
                                .Include(x => x.Transactions)
                                .Where(x => !x.IsCanceled)
                                .Where(x => x.MiladiDate.Date == today)
                                .ToListAsync(ct);
        }
        else
        {
            schedules = await uow.Schedules
                                .Include(x => x.Family)
                                .Include(x => x.PhotoTopic)
                                .Include(x => x.Transactions)
                                .Where(x => x.Id == request.Id)
                                .ToListAsync(ct);
        }

        var scheduleIds = schedules.Select(x => x.Id).ToList();

        var now = DateTime.Now;

        var shortUrls = await uow.ShortUrls
            .Where(x => x.ShortUrlType == ShortUrlTypes.ScheduleDeposit)
            .Where(x => scheduleIds.Contains(x.TypeEntityId ?? 0))
            .Where(x => x.IsActive)
            .Where(x => x.ExpiresAt != null && x.ExpiresAt > now)
            .ToListAsync(ct);

        var data = schedules.Select(x => new SchedulesViewModel
        {
            Id = x.Id,
            Desc = x.Description,
            Date = x.Date,
            BedPrice = 0,
            Duration = x.Duration,
            FamilyId = x.FamilyId,
            FamilyTitle = x.Family.Title,
            HallId = x.HallId,
            LocationTitle = x.Location?.Title ?? "",
            TurnId = x.PhotoTopicId,
            TurnTitle = x.PhotoTopic.Title,
            Time = x.Time,
            ProjectId = x.ProjectId,
            ProjectTitle = x.Project?.Title ?? "",
            PaidPriceInfo = x.Transactions.Sum(t => t.BesPrice).ToString("N0").ToPersianNumber(),
            IsDepositPaid = x.Transactions.Where(t => t.PayRegard == PayRegards.ScheduleDeposit).Sum(t => t.BesPrice) > 0, // net of a reversed (bounced) cheque deposit
            IsDepostNotifSent = shortUrls.Any(s => s.TypeEntityId == x.Id)
        }).ToList();

        return data;
    }
}
