using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Domain.Entities;

namespace Studio.Application.Services.Logging;

/// <summary>
/// Writes sign-in audit rows in its <b>own</b> short-lived scope and unit of work, for the same reasons as
/// <see cref="ProjectActivityLogger"/>: it can never commit, re-save or poison the calling handler's change tracker, and
/// failed attempts are persisted even though the sign-in itself fails. The new scope resolves the tenant from the
/// current HTTP request. A failed write is logged, never thrown.
/// </summary>
public class LoginAuditLogger(
    IServiceScopeFactory scopeFactory,
    IClientInfoAccessor clientInfo,
    ILogger<LoginAuditLogger> logger)
    : ILoginAuditLogger
{
    public async Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();

            uow.LoginAuditLogs.Add(Build(entry, clientInfo.IpAddress, clientInfo.UserAgent, DateTime.UtcNow));

            var saved = await uow.SaveChangesAsync(ct);
            if (!saved.Success)
                logger.LogWarning("Could not write the sign-in audit entry ({Method}, {Outcome}): {Error}",
                    entry.Method, entry.Outcome, saved.Message);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not write the sign-in audit entry ({Method}, {Outcome})", entry.Method, entry.Outcome);
        }
    }

    /// <summary>Maps an attempt to a row, truncating caller-controlled text to the column sizes.</summary>
    internal static LoginAuditLog Build(LoginAuditEntry entry, string ipAddress, string userAgent, DateTime utcNow) => new()
    {
        // The column is datetime2(0) and SQL Server ROUNDS to the nearest second; a value rounded up would lie in the
        // future and drop out of a "up to now" report. Truncating keeps every stored time <= the real time.
        OccurredAtUtc = new DateTime(utcNow.Ticks - utcNow.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc),
        Method = entry.Method,
        Outcome = entry.Outcome,
        UserId = entry.UserId,
        Role = entry.Role,
        AttemptedIdentifier = Truncate(entry.AttemptedIdentifier, LoginAuditLog.IdentifierMaxLength),
        IpAddress = Truncate(ipAddress, LoginAuditLog.IpAddressMaxLength),
        UserAgent = Truncate(userAgent, LoginAuditLog.UserAgentMaxLength)
    };

    private static string Truncate(string value, int maxLength)
        => string.IsNullOrEmpty(value) ? null : value.Length <= maxLength ? value : value[..maxLength];
}
