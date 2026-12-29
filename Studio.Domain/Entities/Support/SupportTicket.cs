using Studio.Domain.Common;
using Studio.Domain.Enums;

namespace Studio.Domain.Entities.Support;

/// <summary>A problem a staff member reported from inside the panel. The platform team handles it across tenants.</summary>
public class SupportTicket : BaseTenantEntity
{
    public const int TextMaxLength = 4000;
    public const int PageUrlMaxLength = 300;
    public const int AppVersionMaxLength = 40;
    public const int UserAgentMaxLength = 400;
    public const int ViewportMaxLength = 20;
    public const int NameMaxLength = 200;
    public const int NoteMaxLength = 1000;

    /// <summary>Chosen by the browser for one form submission, so a repeated click does not file twice.</summary>
    public Guid ClientRequestId { get; set; }

    public SupportTicketKind Kind { get; set; } = SupportTicketKind.Report;

    /// <summary>The FAQ entry the user had read before asking. Not a foreign key: the entry may be deleted later.</summary>
    public int? ReadFaqItemId { get; set; }

    /// <summary>The FAQ entry the platform team made from this question.</summary>
    public int? FaqItemId { get; set; }

    public DateTime CreatedUtc { get; set; }

    /// <summary>Name and role at the time of the report, so the platform list needs no cross-tenant user joins.</summary>
    public string ReporterName { get; set; }
    public string ReporterRole { get; set; }

    public string Description { get; set; }
    public string Expected { get; set; }
    public SupportSeverity Severity { get; set; }
    public SupportTicketStatus Status { get; set; }

    public string PageUrl { get; set; }
    public string AppVersion { get; set; }
    public string UserAgent { get; set; }
    public string Viewport { get; set; }

    /// <summary>Sanitized recent API and script errors.</summary>
    public string ContextJson { get; set; }

    public string StatusNote { get; set; }
    public DateTime? StatusChangedUtc { get; set; }

    /// <summary>Platform admin user name (they have no user row).</summary>
    public string StatusChangedBy { get; set; }

    /// <summary>Set while the report is closed, rejected or a duplicate; attachments are purged some time after.</summary>
    public DateTime? ClosedUtc { get; set; }

    /// <summary>Raised by every answer or status change the reporter can see.</summary>
    public int SupportRevision { get; set; }

    /// <summary>The <see cref="SupportRevision"/> the reporter has opened; lower means unread.</summary>
    public int ReporterSeenRevision { get; set; }

    /// <summary>The reporter wrote last and the platform team has not answered.</summary>
    public bool AwaitingSupport { get; set; }

    public List<SupportTicketAttachment> Attachments { get; set; } = [];
}

/// <summary>
/// One entry of the conversation. Not a <see cref="BaseTenantEntity"/>: a platform admin has no user row, so the sender
/// is stored explicitly.
/// </summary>
public class SupportTicketMessage : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long SupportTicketId { get; set; }

    /// <summary>Chosen by the browser, so a retried send does not post twice.</summary>
    public Guid ClientRequestId { get; set; }

    public SupportSender Sender { get; set; }

    /// <summary>Set for the reporter only.</summary>
    public long? SenderUserId { get; set; }

    public string SenderName { get; set; }
    public string Text { get; set; }

    /// <summary>A platform team note. Never leaves the platform-admin endpoints.</summary>
    public bool IsInternal { get; set; }

    public DateTime CreatedUtc { get; set; }
}

public class SupportTicketAttachment : BaseTenantEntity
{
    public long SupportTicketId { get; set; }
    public string ContentType { get; set; }
    public int Size { get; set; }
    public byte[] Content { get; set; }
}

/// <summary>A "new report" notice waiting to be sent to the platform team.</summary>
public class SupportTicketOutbox : ITenantOwned
{
    public const int ErrorMaxLength = 300;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long SupportTicketId { get; set; }
    public SupportTicket Ticket { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime NextAttemptUtc { get; set; }
    public int Attempts { get; set; }
    public DateTime? SentUtc { get; set; }

    /// <summary>Set when nothing will be sent: notifications off, or given up.</summary>
    public DateTime? AbandonedUtc { get; set; }

    public SupportNotificationChannel? Channel { get; set; }
    public string LastError { get; set; }
}

/// <summary>Platform-wide, single row: where notices go. Bot tokens stay in server configuration.</summary>
public class SupportNotificationSetting
{
    public const int SingleId = 1;
    public const int ChatIdMaxLength = 64;

    public int Id { get; set; } = SingleId;
    public SupportNotificationChannel Channel { get; set; }
    public string TelegramChatId { get; set; }
    public string EitaaChatId { get; set; }
    public string UpdatedBy { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public string ChatIdOf(SupportNotificationChannel channel) => channel switch
    {
        SupportNotificationChannel.Telegram => TelegramChatId,
        SupportNotificationChannel.Eitaa => EitaaChatId,
        _ => null
    };
}
