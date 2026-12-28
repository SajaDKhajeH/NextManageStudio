using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.LoginAudit;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Authentication.Sessions;

public sealed record MyRoleDto(string Name, string Title);

public sealed class MySignInDto
{
    /// <summary>When it happened, UTC.</summary>
    public DateTime OccurredAtUtc { get; set; }
    public bool IsSuccess { get; set; }
    public string IpAddress { get; set; }
    public string UserAgent { get; set; }
}

/// <summary>The caller's active roles, for the role switch of the account menu.</summary>
public sealed record GetMyRolesQuery : IRequest<Result<List<MyRoleDto>>>;

/// <summary>The caller's own latest password sign-ins and refused attempts. Never anyone else's.</summary>
public sealed record GetMyRecentSignInsQuery : IRequest<Result<List<MySignInDto>>>;

public sealed class AccountQueriesHandler(
    IStudioUnitOfWork uow,
    IUserSessionStore store,
    StaffSessionIssuer sessions,
    ICurrentUserService currentUser,
    IOptions<AccountUiOptions> options,
    IOptions<DemoOptions> demo)
    : IRequestHandler<GetMyRolesQuery, Result<List<MyRoleDto>>>,
      IRequestHandler<GetMyRecentSignInsQuery, Result<List<MySignInDto>>>
{
    internal const string DisabledMessage = "این امکان فعال نیست";
    internal const int RecentCount = 10;

    public async Task<Result<List<MyRoleDto>>> Handle(GetMyRolesQuery request, CancellationToken ct)
    {
        // SwitchRole needs sessions, so without them there is nothing to choose.
        if (!options.Value.Enabled || !sessions.Enabled)
            return Result<List<MyRoleDto>>.NotFound(DisabledMessage);

        var user = await store.FindUserAsync(currentUser.UserId, ct);
        return Result<List<MyRoleDto>>.Ok(user == null
            ? []
            : LoginRoles.Offered(user.Roles, x => x.UserRoleId == currentUser.UserRoleId).Select(x => new MyRoleDto(x.Name, x.Title)).ToList());
    }

    public async Task<Result<List<MySignInDto>>> Handle(GetMyRecentSignInsQuery request, CancellationToken ct)
    {
        if (!options.Value.Enabled)
            return Result<List<MySignInDto>>.NotFound(DisabledMessage);
        // One shared account: the list would show the other visitors.
        if (demo.Value.Enabled)
            return Result<List<MySignInDto>>.Forbidden(DemoOptions.RefusedMessage);

        var rows = await Own(uow.LoginAuditLogs.AsNoTracking(), currentUser.UserId)
            .Select(x => new { x.OccurredAtUtc, x.Outcome, x.IpAddress, x.UserAgent })
            .ToListAsync(ct);

        return Result<List<MySignInDto>>.Ok(rows.Select(x => new MySignInDto
        {
            OccurredAtUtc = DateTime.SpecifyKind(x.OccurredAtUtc, DateTimeKind.Utc),
            IsSuccess = x.Outcome == LoginOutcomes.Succeeded,
            IpAddress = x.IpAddress,
            UserAgent = x.UserAgent
        }).ToList());
    }

    /// <summary>Newest first. The half-way steps (role choice, code asked) are not sign-ins and are left out.</summary>
    internal static IQueryable<LoginAuditLog> Own(IQueryable<LoginAuditLog> log, long userId)
        => log.Where(x => x.UserId == userId && x.EventType == null && x.Method == LoginMethods.Password
                          && (x.Outcome == LoginOutcomes.Succeeded || LoginAuditRules.FailedOutcomes.Contains(x.Outcome)))
            .OrderByDescending(x => x.OccurredAtUtc)
            .ThenByDescending(x => x.Id)
            .Take(RecentCount);
}
