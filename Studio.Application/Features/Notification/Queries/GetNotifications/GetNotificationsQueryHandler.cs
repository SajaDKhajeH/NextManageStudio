using Studio.Application.Common.Interfaces;
using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public class GetNotificationsQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService
) : IRequestHandler<GetNotificationsQuery, PaginatedResultDto<GetNotificationsDto>>
{
    public async Task<PaginatedResultDto<GetNotificationsDto>> Handle(GetNotificationsQuery request,
        CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var notifQuery = uow.Notifications
            .IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Deleted == false)
            .AsQueryable();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            notifQuery = notifQuery.Where
            (x =>
                x.Text.Contains(request.SearchText) ||
                x.Person.FirstName.Contains(request.SearchText) ||
                x.Person.LastName.Contains(request.SearchText) ||
                x.Mobile.Contains(request.SearchText)
            );
        }

        if (request.ProjectId.HasValue)
        {
            notifQuery = notifQuery.Where(x => x.ProjectId == request.ProjectId);
        }

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate && fromDate.IsValidDate)
        {
            var miladi = fromDate.MiladiDate;
            notifQuery = notifQuery.Where(x => x.SendAt.Date >= miladi);
        }

        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate && toDate.IsValidDate)
        {
            var miladi = toDate.MiladiDate;
            notifQuery = notifQuery.Where(x => x.SendAt.Date <= miladi);
        }

        if (request.FamilyId.HasValue)
        {
            var family = await uow.Families
                .Where(x => x.Id == request.FamilyId)
                .SingleOrDefaultAsync(ct);
            if (family != null)
            {
                var familyPersons = new List<long>();
                if (family.FatherId.HasValue)
                {
                    familyPersons.Add(family.FatherId.Value);
                }

                if (family.MotherId.HasValue)
                {
                    familyPersons.Add(family.MotherId.Value);
                }

                notifQuery = notifQuery.Where(x => familyPersons.Contains(x.PersonId ?? 0));
            }
        }

        if (request.CreatorId.HasValue)
        {
            notifQuery = notifQuery.Where(x => x.CreatedById == request.CreatorId);
        }

        if (request.IsFailed)
        {
            notifQuery = notifQuery.Where(x => x.SentTime == null && x.FailedTime != null);
        }

        var now = DateTime.UtcNow;

        var totalCount = await notifQuery.CountAsync(ct);

        var notifications = await notifQuery
            .OrderByDescending(f => f.CreationTime)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new GetNotificationsDto
            {
                Id = x.Id,
                CreationDateTime = x.CreationTime.ToShamsiWithTime(),
                Mobile = x.Mobile,
                Text = x.Text,
                Creator = x.CreatedBy == null ? "سیستم" : $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
                SendDateTime = x.SendAt.ToShamsiWithTime(),
                Status = x.FailedTime != null ? -1 : x.SentTime == null ? (x.SendAt < now ? 1 : 2) : 3
            }).ToListAsync(ct);

        return new PaginatedResultDto<GetNotificationsDto>
        {
            Items = notifications,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}