using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="ISupportTicketStore"/>
public sealed class SupportTicketStore(StudioDbContext db) : ISupportTicketStore
{
    private IQueryable<SupportTicket> AllTickets => db.Set<SupportTicket>().IgnoreQueryFilters();
    private IQueryable<SupportTicketOutbox> AllNotices => db.Set<SupportTicketOutbox>().IgnoreQueryFilters();

    public void Add(SupportTicket ticket, SupportTicketOutbox notice)
    {
        notice.Ticket = ticket;
        db.Set<SupportTicket>().Add(ticket);
        db.Set<SupportTicketOutbox>().Add(notice);
    }

    public Task<long?> FindIdByClientRequestAsync(Guid clientRequestId, long userId, CancellationToken ct)
        => db.Set<SupportTicket>().AsNoTracking()
            .Where(x => x.ClientRequestId == clientRequestId && x.CreatedById == userId)
            .Select(x => (long?)x.Id)
            .FirstOrDefaultAsync(ct);

    public Task<int> CountByUserSinceAsync(long userId, DateTime sinceUtc, CancellationToken ct)
        => db.Set<SupportTicket>().CountAsync(x => x.CreatedById == userId && x.CreatedUtc >= sinceUtc, ct);

    public async Task<(List<SupportTicketRow> Items, int Total, int NewCount)> SearchAllTenantsAsync(
        SupportTicketFilter filter, CancellationToken ct)
    {
        var query = AllTickets.AsNoTracking();
        if (filter.TenantId is { } tenantId)
            query = query.Where(x => x.TenantId == tenantId);
        if (filter.Status is { } status)
            query = query.Where(x => x.Status == status);
        if (filter.Severity is { } severity)
            query = query.Where(x => x.Severity == severity);

        var total = await query.CountAsync(ct);
        var newCount = await AllTickets.CountAsync(x => x.Status == SupportTicketStatus.New, ct);
        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip(filter.PageIndex * filter.PageSize)
            .Take(filter.PageSize)
            .Select(x => new SupportTicketRow(
                x.Id, x.TenantId,
                db.Set<Tenant>().Where(t => t.Id == x.TenantId).Select(t => t.BusinessName ?? t.FullName).FirstOrDefault(),
                x.ReporterName,
                x.Description.Length > 160 ? x.Description.Substring(0, 160) : x.Description,
                x.Severity, x.Status, x.PageUrl, x.CreatedUtc,
                db.Set<SupportTicketAttachment>().IgnoreQueryFilters().Count(a => a.SupportTicketId == x.Id)))
            .ToListAsync(ct);
        return (items, total, newCount);
    }

    public async Task<SupportTicketDetail> GetDetailAnyTenantAsync(long id, CancellationToken ct)
    {
        var ticket = await AllTickets.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (ticket == null)
            return null;

        var tenant = await db.Set<Tenant>().AsNoTracking().Where(x => x.Id == ticket.TenantId)
            .Select(x => new { Name = x.BusinessName ?? x.FullName, x.DomainName })
            .FirstOrDefaultAsync(ct);
        var attachments = await db.Set<SupportTicketAttachment>().IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.SupportTicketId == id)
            .OrderBy(x => x.Id)
            .Select(x => new SupportAttachmentInfo(x.Id, x.ContentType, x.Size))
            .ToListAsync(ct);
        var notificationError = await AllNotices.AsNoTracking()
            .Where(x => x.SupportTicketId == id && x.SentUtc == null)
            .Select(x => x.LastError)
            .FirstOrDefaultAsync(ct);

        return new SupportTicketDetail(ticket.Id, ticket.TenantId, tenant?.Name, tenant?.DomainName, ticket.ReporterName,
            ticket.ReporterRole, ticket.CreatedById, ticket.Description, ticket.Expected, ticket.Severity, ticket.Status,
            ticket.PageUrl, ticket.AppVersion, ticket.UserAgent, ticket.Viewport, ticket.ContextJson, ticket.CreatedUtc,
            ticket.StatusNote, ticket.StatusChangedUtc, ticket.StatusChangedBy, attachments, notificationError);
    }

    public Task<SupportTicket> FindAnyTenantAsync(long id, CancellationToken ct)
        => AllTickets.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<(string ContentType, byte[] Content)?> GetAttachmentAnyTenantAsync(long attachmentId, CancellationToken ct)
    {
        var file = await db.Set<SupportTicketAttachment>().IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == attachmentId)
            .Select(x => new { x.ContentType, x.Content })
            .FirstOrDefaultAsync(ct);
        return file == null ? null : (file.ContentType, file.Content);
    }

    public Task<SupportNotificationSetting> GetSettingAsync(CancellationToken ct)
        => db.Set<SupportNotificationSetting>().FirstOrDefaultAsync(x => x.Id == SupportNotificationSetting.SingleId, ct);

    public void AddSetting(SupportNotificationSetting setting) => db.Set<SupportNotificationSetting>().Add(setting);

    public Task<List<SupportTicketOutbox>> GetDueNoticesAllTenantsAsync(DateTime utcNow, int take, CancellationToken ct)
        => AllNotices.Include(x => x.Ticket)
            .Where(x => x.SentUtc == null && x.AbandonedUtc == null && x.NextAttemptUtc <= utcNow)
            .OrderBy(x => x.Id)
            .Take(take)
            .ToListAsync(ct);

    public Task<List<SupportTicketOutbox>> GetPendingNoticesAllTenantsAsync(CancellationToken ct)
        => AllNotices.Where(x => x.SentUtc == null && x.AbandonedUtc == null).ToListAsync(ct);

    public Task<string> GetTenantNameAsync(int tenantId, CancellationToken ct)
        => db.Set<Tenant>().Where(x => x.Id == tenantId).Select(x => x.BusinessName ?? x.FullName).FirstOrDefaultAsync(ct);

    public Task<int> PurgeAttachmentsAllTenantsAsync(DateTime closedBeforeUtc, CancellationToken ct)
        => db.Set<SupportTicketAttachment>().IgnoreQueryFilters()
            .Where(a => AllTickets.Any(t => t.Id == a.SupportTicketId && t.ClosedUtc != null && t.ClosedUtc < closedBeforeUtc))
            .ExecuteDeleteAsync(ct);
}
