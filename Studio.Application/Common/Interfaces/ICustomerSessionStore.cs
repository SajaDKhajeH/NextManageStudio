using Studio.Domain.Entities;

namespace Studio.Application.Common.Interfaces;

/// <summary>Customer-panel sessions of the current tenant. Every method applies at once.</summary>
public interface ICustomerSessionStore
{
    /// <summary>Saves the new session and deletes the person's ended ones, so the table keeps only what is in use.</summary>
    Task StartAsync(CustomerSession session, CancellationToken ct);

    /// <summary>
    /// The session is live and the person is still a parent of a family with the mobile that signed in.
    /// </summary>
    Task<bool> IsValidAsync(long personId, Guid sid, DateTime utcNow, CancellationToken ct);

    Task RevokeAsync(long personId, Guid sid, DateTime utcNow, CancellationToken ct);
}
