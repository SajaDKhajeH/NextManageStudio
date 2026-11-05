using Studio.Application.Common.Interfaces;
using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedules;

public class GetNotificationSchedulesQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService
) : IRequestHandler<GetNotificationSchedulesQuery, PaginatedResultDto<GetNotificationSchedulesDto>>
{
    public async Task<PaginatedResultDto<GetNotificationSchedulesDto>> Handle(GetNotificationSchedulesQuery request,
        CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var notifQuery = uow.NotificationSchedules
            .IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Deleted == false)
            .Where(x => x.SentAt == null)
            .AsQueryable();

        if (request.NotificationTemplateId.HasValue)
        {
            notifQuery = notifQuery.Where(x => x.TemplateId == request.NotificationTemplateId);
        }

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate && fromDate.IsValidDate)
        {
            var miladi = fromDate.MiladiDate;
            notifQuery = notifQuery.Where(x => x.SendAt >= miladi);
        }
        
        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate && toDate.IsValidDate)
        {
            var miladi = toDate.MiladiDate;
            notifQuery = notifQuery.Where(x => x.SendAt <= miladi);
        }

        var totalCount = await notifQuery.CountAsync(ct);

        var data = await notifQuery
            .OrderByDescending(f => f.SendAt)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Id,
                x.EntityName,
                x.EntityId,
                x.SendAt,
                x.Template.Title
            }).ToListAsync(ct);

        var notifications = data.Select(x => new GetNotificationSchedulesDto
        {
            Id = x.Id,
            SendAtDate = x.SendAt.ToShamsi() +
                         (x.SendAt.TimeOfDay == TimeSpan.Zero ? "" : "-" + x.SendAt.TimeOfDay.ToTime()),
            Title = x.Title +
                    $"({(x.EntityName == "Project" ? uow.Projects
                        .Where(y => y.Id == x.EntityId)
                        .Select(y => y.Title)
                        .SingleOrDefault() : x.EntityName)})"
        }).ToList();

        return new PaginatedResultDto<GetNotificationSchedulesDto>
        {
            Items = notifications,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}