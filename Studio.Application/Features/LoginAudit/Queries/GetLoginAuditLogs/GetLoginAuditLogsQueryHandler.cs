using Studio.Domain.Enums;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;

public class GetLoginAuditLogsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetLoginAuditLogsQuery, Result<PaginatedResultDto<LoginAuditLogDto>>>
{
    public async Task<Result<PaginatedResultDto<LoginAuditLogDto>>> Handle(GetLoginAuditLogsQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = LoginAuditRules.NormalizePaging(request.PageIndex, request.PageSize);

        var query = uow.LoginAuditLogs.AsNoTracking();

        if (request.EventType.HasValue)
            query = query.Where(x => x.EventType == request.EventType.Value);
        else if (request.Category == LoginAuditCategory.SignIns)
            query = query.Where(x => x.EventType == null);
        else if (request.Category == LoginAuditCategory.Security)
            query = query.Where(x => x.EventType != null);

        if (request.From.HasValue)
        {
            var from = request.From.Value.UtcDateTime;
            query = query.Where(x => x.OccurredAtUtc >= from);
        }
        if (request.To.HasValue)
        {
            var to = request.To.Value.UtcDateTime;
            query = query.Where(x => x.OccurredAtUtc < to);
        }
        if (request.Method.HasValue)
            query = query.Where(x => x.Method == request.Method.Value);
        if (request.Outcome.HasValue)
            query = query.Where(x => x.Outcome == request.Outcome.Value);
        if (request.Succeeded.HasValue)
        {
            query = request.Succeeded.Value
                ? query.Where(x => x.Outcome == LoginOutcomes.Succeeded)
                : query.Where(x => LoginAuditRules.FailedOutcomes.Contains(x.Outcome));
        }
        if (request.UserId.HasValue)
            query = query.Where(x => x.UserId == request.UserId.Value);
        if (!string.IsNullOrWhiteSpace(request.IpAddress))
        {
            var ip = request.IpAddress.Trim();
            query = query.Where(x => x.IpAddress == ip);
        }
        if (!string.IsNullOrWhiteSpace(request.SearchText))
        {
            var search = request.SearchText.Trim();
            query = query.Where(x => x.AttemptedIdentifier.Contains(search) || x.IpAddress.Contains(search));
        }

        var total = await query.CountAsync(ct);

        // Page first, then resolve display names for just this page (a correlated lookup, not a per-row round trip).
        var rows = await query
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.Id)
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.OccurredAtUtc,
                x.Method,
                x.Outcome,
                x.UserId,
                FullName = uow.Persons
                    .Where(p => p.Id == x.UserId)
                    .Select(p => p.FirstName + " " + p.LastName)
                    .FirstOrDefault(),
                x.AttemptedIdentifier,
                x.Role,
                x.IpAddress,
                x.UserAgent,
                x.EventType,
                ActorName = uow.Persons
                    .Where(p => p.Id == x.ActorUserId)
                    .Select(p => p.FirstName + " " + p.LastName)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        return Result<PaginatedResultDto<LoginAuditLogDto>>.Ok(new PaginatedResultDto<LoginAuditLogDto>
        {
            Items = rows.Select(x => new LoginAuditLogDto
            {
                Id = x.Id,
                OccurredAtUtc = DateTime.SpecifyKind(x.OccurredAtUtc, DateTimeKind.Utc),
                Method = x.Method.ToString(),
                Outcome = x.Outcome.ToString(),
                IsSuccess = x.Outcome == LoginOutcomes.Succeeded,
                UserId = x.UserId,
                FullName = x.FullName,
                AttemptedIdentifier = x.AttemptedIdentifier,
                Role = x.Role?.ToString(),
                IpAddress = x.IpAddress,
                UserAgent = x.UserAgent,
                EventType = x.EventType?.ToString(),
                ActorName = x.ActorName
            }).ToList(),
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = total
        });
    }
}
