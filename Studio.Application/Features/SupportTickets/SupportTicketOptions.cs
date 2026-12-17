namespace Studio.Application.Features.SupportTickets;

/// <summary>Customer error reports. Bot tokens come from server configuration only; chat ids are set in the admin panel.</summary>
public sealed class SupportTicketOptions
{
    public const string SectionName = "SupportTickets";

    /// <summary>Shows the report button to staff and accepts reports.</summary>
    public bool Enabled { get; set; }

    /// <summary>Environment named in notices; the host environment name when empty (stage may run as Production).</summary>
    public string EnvironmentLabel { get; set; }

    public int ReportsPerUserPer10Minutes { get; set; } = 5;
    public int RepliesPerUserPer10Minutes { get; set; } = 20;
    public int AttachmentRetentionDays { get; set; } = 90;

    public SupportBotOptions Telegram { get; set; } = new() { BaseUrl = "https://api.telegram.org" };
    public SupportBotOptions Eitaa { get; set; } = new() { BaseUrl = "https://eitaayar.ir" };
}

public sealed class SupportBotOptions
{
    public string Token { get; set; }
    public string BaseUrl { get; set; }
}
