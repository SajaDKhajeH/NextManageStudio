using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

public sealed record SupportTicketFilter(int? TenantId, SupportTicketStatus? Status, SupportSeverity? Severity, int PageIndex, int PageSize,
    SupportTicketKind? Kind = null, bool? AwaitingSupport = null);

public sealed record SupportTicketRow(long Id, int TenantId, string TenantName, string ReporterName, string Description,
    SupportSeverity Severity, SupportTicketStatus Status, string PageUrl, DateTime CreatedUtc, int Attachments, bool AwaitingSupport,
    SupportTicketKind Kind, int? FaqItemId);

public sealed record SupportMessageDto(long Id, SupportSender Sender, string SenderName, string Text, bool IsInternal,
    DateTime CreatedUtc);

/// <summary>A report as studio staff see it: no internal note, platform account name or technical context.</summary>
public sealed record SupportThreadRow(long Id, string ReporterName, string Description, SupportSeverity Severity,
    SupportTicketStatus Status, DateTime CreatedUtc, bool Unread, SupportTicketKind Kind, bool AwaitingSupport);

public sealed record SupportThread(long Id, string ReporterName, string Description, string Expected, SupportSeverity Severity,
    SupportTicketStatus Status, string PageUrl, DateTime CreatedUtc, string StatusNote, DateTime? StatusChangedUtc,
    int Revision, List<SupportMessageDto> Messages, List<SupportAttachmentInfo> Attachments, SupportTicketKind Kind, bool AwaitingSupport);

public sealed record SupportAttachmentInfo(long Id, string ContentType, int Size);

public sealed record SupportTicketDetail(long Id, int TenantId, string TenantName, string TenantDomain, string ReporterName,
    string ReporterRole, long UserId, string Description, string Expected, SupportSeverity Severity, SupportTicketStatus Status,
    string PageUrl, string AppVersion, string UserAgent, string Viewport, string ContextJson, DateTime CreatedUtc,
    string StatusNote, DateTime? StatusChangedUtc, string StatusChangedBy, List<SupportAttachmentInfo> Attachments,
    string NotificationError, List<SupportMessageDto> Messages, SupportTicketKind Kind, bool AwaitingSupport, int? ReadFaqItemId,
    int? FaqItemId);

/// <summary>
/// Support reports. Methods named <c>...AllTenants</c> / <c>...AnyTenant</c> cross the tenant filters and are only for
/// platform-admin handlers and the notification worker; everything else is scoped to the current tenant.
/// A <c>reporterUserId</c> limits a call to that user's own reports. Staff reads never return internal notes.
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

    /// <summary>The user's reports, or the whole studio's when <paramref name="reporterUserId"/> is null.</summary>
    Task<(List<SupportThreadRow> Items, int Total)> ListAsync(long? reporterUserId, int pageIndex, int pageSize, CancellationToken ct);

    /// <summary>Attachments are listed for the user's own report only.</summary>
    Task<SupportThread> GetThreadAsync(long id, long? reporterUserId, CancellationToken ct);
    Task<int> CountUnreadAsync(long reporterUserId, CancellationToken ct);
    Task<SupportTicket> FindOwnAsync(long id, long reporterUserId, CancellationToken ct);
    Task<(string ContentType, byte[] Content)?> GetOwnAttachmentAsync(long attachmentId, long reporterUserId, CancellationToken ct);
    Task<int> CountRepliesByUserSinceAsync(long userId, DateTime sinceUtc, CancellationToken ct);
    void AddMessage(SupportTicketMessage message);
    Task<bool> MessageExistsAnyTenantAsync(int tenantId, long ticketId, Guid clientRequestId, CancellationToken ct);

    Task<SupportNotificationSetting> GetSettingAsync(CancellationToken ct);
    void AddSetting(SupportNotificationSetting setting);

    /// <summary>Unsent notices that are due, tracked, with their ticket.</summary>
    Task<List<SupportTicketOutbox>> GetDueNoticesAllTenantsAsync(DateTime utcNow, int take, CancellationToken ct);
    Task<List<SupportTicketOutbox>> GetPendingNoticesAllTenantsAsync(CancellationToken ct);
    Task<string> GetTenantNameAsync(int tenantId, CancellationToken ct);
    Task<int> PurgeAttachmentsAllTenantsAsync(DateTime closedBeforeUtc, CancellationToken ct);
}
