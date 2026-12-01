using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public class GetNotificationsQueryHandler(
    IStudioUnitOfWork uow) : IRequestHandler<GetNotificationsQuery, PaginatedResultDto<GetNotificationsDto>>
{
    public async Task<PaginatedResultDto<GetNotificationsDto>> Handle(GetNotificationsQuery request,
        CancellationToken ct)
    {
        // Tenant + soft-delete scoping comes from the Notification query filter (SEC-DB01).
        var notifQuery = uow.Notifications.AsNoTracking();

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

        var now = DateTime.Now;

        var totalCount = await notifQuery.CountAsync(ct);

        // CreatedBy is a required navigation, so projecting x.CreatedBy.* makes EF INNER JOIN the user table with its
        // tenant/soft-delete filter: a notification created by the system seed user (another tenant's, soft-deleted
        // Person) vanished from the page while still being counted. Read the creator id and resolve names separately.
        var page = await notifQuery
            .OrderByDescending(f => f.CreationTime)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Id,
                x.CreationTime,
                x.Mobile,
                x.Text,
                x.CreatedById,
                x.SendAt,
                x.FailedTime,
                x.SentTime
            }).ToListAsync(ct);

        var creatorIds = page.Select(x => x.CreatedById).Distinct().ToArray();
        var creators = await uow.Users.AsNoTracking()
            .Where(x => creatorIds.Contains(x.Id))
            .Select(x => new { x.Id, x.FirstName, x.LastName })
            .ToDictionaryAsync(x => x.Id, ct);

        var notifications = page.Select(x => new GetNotificationsDto
        {
            Id = x.Id,
            CreationDateTime = x.CreationTime.ToShamsiWithTime(),
            Mobile = x.Mobile,
            Text = x.Text,
            Creator = creators.TryGetValue(x.CreatedById, out var creator) ? $"{creator.FirstName} {creator.LastName}" : "سیستم",
            SendDateTime = x.SendAt.ToShamsiWithTime(),
            Status = x.FailedTime != null ? -1 : x.SentTime != null ? 3 : (x.SendAt < now ? 1 : 2)
        }).ToList();

        return new PaginatedResultDto<GetNotificationsDto>
        {
            Items = notifications,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}