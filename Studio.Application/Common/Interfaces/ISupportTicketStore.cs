using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

public sealed record SupportTicketFilter(int? TenantId, SupportTicketStatus? Status, SupportSeverity? Severity, int PageIndex, int PageSize);

public sealed record SupportTicketRow(long Id, int TenantId, string TenantName, string ReporterName, string Description,
    SupportSeverity Severity, SupportTicketStatus Status, string PageUrl, DateTime CreatedUtc, int Attachments);

public sealed record SupportAttachmentInfo(long Id, string ContentType, int Size);

public sealed record SupportTicketDetail(long Id, int TenantId, string TenantName, string TenantDomain, string ReporterName,
    string ReporterRole, long UserId, string Description, string Expected, SupportSeverity Severity, SupportTicketStatus Status,
    string PageUrl, string AppVersion, string UserAgent, string Viewport, string ContextJson, DateTime CreatedUtc,
    string StatusNote, DateTime? StatusChangedUtc, string StatusChangedBy, List<SupportAttachmentInfo> Attachments,
    string NotificationError);

/// <summary>
/// Support reports. Methods named <c>...AllTenants</c> / <c>...AnyTenant</c> cross the tenant filters and are only for
/// platform-admin handlers and the notification worker; everything else is scoped to the current tenant.
/// </summary>
public interface ISupportTicketStore
{
    void Add(SupportTicket ticket, SupportTicketOutbox notice);
    Task<long?> FindIdByClientRequestAsync(Guid clientRequestId, long userId, CancellationToken ct);
    Task<int> CountByUserSinceAsync(long userId, DateTime sinceUtc, CancellationToken ct);

    Task<(List<SupportTicketRow> Items, int Total, int NewCount)> SearchAllTenantsAsync(SupportTicketFilter filter, CancellationToken ct);
    Task<SupportTicketDetail> GetDetailAnyTenantAsync(long id, CancellationToken ct);
    Task<SupportTicket> FindAnyTenantAsync(long id, CancellationToken ct);
    Task<(string ContentType, byte[] Content)?> GetAttachmentAnyTenantAsync(long attachmentId, CancellationToken ct);

    Task<SupportNotificationSetting> GetSettingAsync(CancellationToken ct);
    void AddSetting(SupportNotificationSetting setting);

    /// <summary>Unsent notices that are due, tracked, with their ticket.</summary>
    Task<List<SupportTicketOutbox>> GetDueNoticesAllTenantsAsync(DateTime utcNow, int take, CancellationToken ct);
    Task<List<SupportTicketOutbox>> GetPendingNoticesAllTenantsAsync(CancellationToken ct);
    Task<string> GetTenantNameAsync(int tenantId, CancellationToken ct);
    Task<int> PurgeAttachmentsAllTenantsAsync(DateTime closedBeforeUtc, CancellationToken ct);
}
