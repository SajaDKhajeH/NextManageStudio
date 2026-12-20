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
        // OTP rows are left out altogether, not masked: the SearchText filter below would still match the code.
        // Staff reading a live code could sign in as that customer or reset a manager's password (SEC-N05).
        var notifQuery = uow.Notifications.AsNoTracking().Where(x => x.OTPCode == null);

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
                .AsNoTracking()
                .Where(x => x.Id == request.FamilyId)
                .Select(x => new { x.FatherId, x.MotherId })
                .SingleOrDefaultAsync(ct);

            var familyPersons = new List<long>();
            if (family?.FatherId != null) familyPersons.Add(family.FatherId.Value);
            if (family?.MotherId != null) familyPersons.Add(family.MotherId.Value);

            // Notifications are linked by person, but some rows only carry the mobile number
            // (PersonId null), so also match the parents' mobiles.
            var familyMobiles = familyPersons.Count == 0
                ? new List<string>()
                : await uow.Persons.AsNoTracking()
                    .Where(p => familyPersons.Contains(p.Id) && p.Mobile != null && p.Mobile != "")
                    .Select(p => p.Mobile)
                    .ToListAsync(ct);

            // An unknown family or one without parents must yield an empty list, not every SMS.
            notifQuery = notifQuery.Where(x =>
                (x.PersonId != null && familyPersons.Contains(x.PersonId.Value)) ||
                familyMobiles.Contains(x.Mobile));
        }

        if (request.CreatorId.HasValue)
        {
            notifQuery = notifQuery.Where(x => x.CreatedById == request.CreatorId);
        }

        if (request.IsFailed)
        {
            notifQuery = notifQuery.Where(x => x.SentTime == null && !x.Canceled && x.FailedTime != null);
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
                x.FailedText,
                x.SentTime,
                x.Canceled
            }).ToListAsync(ct);

        var creatorIds = page.Select(x => x.CreatedById).Distinct().ToArray();
        var creators = await uow.Users.AsNoTracking()
            .Where(x => creatorIds.Contains(x.Id))
            .Select(x => new { x.Id, x.FirstName, x.LastName })
            .ToDictionaryAsync(x => x.Id, ct);

        var notifications = page.Select(x =>
        {
            var status = GetNotificationsDto.StatusOf(x.SentTime, x.Canceled, x.FailedTime, x.SendAt, now);
            return new GetNotificationsDto
            {
                Id = x.Id,
                CreationDateTime = x.CreationTime.ToShamsiWithTime(),
                Mobile = x.Mobile,
                Text = x.Text,
                Creator = creators.TryGetValue(x.CreatedById, out var creator) ? $"{creator.FirstName} {creator.LastName}" : "سیستم",
                SendDateTime = x.SendAt.ToShamsiWithTime(),
                Status = status,
                // A successful retry clears FailedTime but keeps the old text, so it is not sent for such rows.
                FailedText = status == -1 ? x.FailedText : null
            };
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