using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Queries;

public sealed class GetAlertSummaryQuery : IRequest<Result<AlertSummaryDto>>;

public sealed class GetAlertSummaryQueryHandler(IAlertStore store, IAlertAccess access)
    : IRequestHandler<GetAlertSummaryQuery, Result<AlertSummaryDto>>
{
    public async Task<Result<AlertSummaryDto>> Handle(GetAlertSummaryQuery request, CancellationToken ct)
    {
        var viewer = await access.GetViewerAsync(ct);
        if (viewer is null)
            return Result<AlertSummaryDto>.Failed(ErrorType.Forbidden, "شما اجازه استفاده از مرکز هشدار را ندارید");
        var summary = await store.GetSummaryAsync(viewer, DateTime.UtcNow, ct);
        summary.Enabled = (await store.PeekSettingsAsync(ct))?.Enabled == true;
        return Result<AlertSummaryDto>.Ok(summary);
    }
}

public sealed class GetAlertLookupsQuery : IRequest<Result<AlertLookupsDto>>;

public sealed class GetAlertLookupsQueryHandler(IAlertStore store, IAlertAccess access)
    : IRequestHandler<GetAlertLookupsQuery, Result<AlertLookupsDto>>
{
    public async Task<Result<AlertLookupsDto>> Handle(GetAlertLookupsQuery request, CancellationToken ct)
    {
        var viewer = await access.GetViewerAsync(ct);
        if (viewer is null)
            return Result<AlertLookupsDto>.Failed(ErrorType.Forbidden, "شما اجازه استفاده از مرکز هشدار را ندارید");
        return Result<AlertLookupsDto>.Ok(await store.GetLookupsAsync(ct));
    }
}

/// <summary>GET /Alert/Workspace — one call per tab; <c>pageIndex</c> is 1-based as sent by the frontend.</summary>
public sealed class GetAlertWorkspaceQuery : IRequest<Result<AlertWorkspaceDto>>
{
    public int SchemaVersion { get; set; } = 2;
    public string Tab { get; set; } = "active";
    public string Category { get; set; } = "all";
    public string Kind { get; set; } = "all";
    public string Priority { get; set; } = "all";
    public string Read { get; set; } = "all";
    public string Q { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 30;
}

public sealed class GetAlertWorkspaceQueryHandler(IStudioUnitOfWork uow, IAlertStore store, IAlertAccess access, ICurrentTenantService tenant)
    : IRequestHandler<GetAlertWorkspaceQuery, Result<AlertWorkspaceDto>>
{
    public const int MaxPageSize = 100;
    private static readonly string[] Tabs = ["active", "history", "rules", "settings", "reports", "help"];
    private static readonly string[] Priorities = ["all", "critical", "important", "normal"];
    private static readonly string[] Reads = ["all", "unread", "read"];

    public async Task<Result<AlertWorkspaceDto>> Handle(GetAlertWorkspaceQuery r, CancellationToken ct)
    {
        var viewer = await access.GetViewerAsync(ct);
        if (viewer is null)
            return Result<AlertWorkspaceDto>.Failed(ErrorType.Forbidden, "شما اجازه استفاده از مرکز هشدار را ندارید");

        var tab = (r.Tab ?? "active").ToLowerInvariant();
        var category = (r.Category ?? "all").ToLowerInvariant();
        var priority = (r.Priority ?? "all").ToLowerInvariant();
        var read = (r.Read ?? "all").ToLowerInvariant();
        if (r.SchemaVersion != 2 || !Tabs.Contains(tab) || !Priorities.Contains(priority) || !Reads.Contains(read)
            || (category != "all" && !AlertCatalog.TryParseCategory(category, out _)))
            return Result<AlertWorkspaceDto>.Invalid("پارامترهای درخواست معتبر نیست");

        if (tab == "rules" && viewer.CanManage && !await store.HasReadyRulesAsync(ct))
        {
            var added = await AddReadyRulesAsync(ct);
            if (!added.Success)
                return Result<AlertWorkspaceDto>.Failed(added.ErrorType, added.Message);
        }

        var now = DateTime.UtcNow;
        var settings = await store.GetSettingsAsync(ct);
        var dto = new AlertWorkspaceDto
        {
            Currency = await store.IsTomanAsync(ct) ? "تومان" : "ریال",
            CanManage = viewer.CanManage,
            Summary = await store.GetSummaryAsync(viewer, now, ct),
            Settings = AlertMapper.ToDto(settings ?? new Domain.Entities.Alerts.AlertSettings(), store),
            Capabilities = AlertMapper.Capabilities(),
        };

        if (tab is "active" or "history")
        {
            var size = Math.Clamp(r.PageSize, 1, MaxPageSize);
            var filter = new AlertListFilter(tab, category, priority, read, r.Q?.Trim(), Math.Max(1, r.PageIndex), size);
            (dto.Alerts, dto.TotalCount) = await store.ListAsync(viewer, filter, now, ct);
        }
        else if (tab == "rules" && viewer.CanManage)
        {
            dto.Rules = (await store.GetRulesAsync(ct)).OrderBy(x => x.Id).Select(x => AlertMapper.ToDto(x, store)).ToList();
        }
        else if (tab == "reports")
        {
            dto.Report = await store.GetReportAsync(viewer, ct);
        }
        return Result<AlertWorkspaceDto>.Ok(dto);
    }

    /// <summary>
    /// The first look at the rules gives the studio its ready-made ones, so the manager can read and change them before
    /// switching anything on. They are inert until then.
    /// </summary>
    private Task<Result<bool>> AddReadyRulesAsync(CancellationToken ct)
        => uow.ExecuteInTransactionAsync(async token =>
        {
            await uow.AcquireExclusiveLockAsync(AlertLocks.For(tenant.CurrentTenant.TenantId), token);
            await store.AddReadyRulesAsync(await store.GetOrCreateSettingsAsync(token), token);
            var save = await uow.SaveChangesAsync(token);
            return save.Success ? Result<bool>.Ok(true) : Result<bool>.Failed(save.ErrorType, save.Message);
        }, ct);
}
