using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

/// <summary>One messenger the platform team can be told through.</summary>
public interface ISupportNotifier
{
    SupportNotificationChannel Channel { get; }

    /// <summary>A bot token is present in server configuration.</summary>
    bool IsConfigured { get; }

    /// <returns>Null when sent; otherwise a short reason that never contains the token or the request address.</returns>
    Task<string> SendAsync(string chatId, string text, CancellationToken ct);
}
