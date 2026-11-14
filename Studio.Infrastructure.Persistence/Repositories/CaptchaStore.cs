using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using System.Security.Cryptography;
using System.Text;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="ICaptchaStore"/>
/// <remarks>Set-based <c>ExecuteUpdateAsync</c> with an explicit <c>TenantId</c> predicate.</remarks>
public sealed class CaptchaStore(StudioDbContext db) : ICaptchaStore
{
    public async Task<bool> TryConsumeAsync(long captchaId, string code, int tenantId, DateTime now, CancellationToken ct)
    {
        // Explicit-tenant port: bypass the AuthKey filter so it behaves the same in any context scope (DOM-01).
        var consumed = await db.Set<AuthKey>()
            .IgnoreQueryFilters()
            .Where(x => x.Id == captchaId && x.TenantId == tenantId && !x.Authenticated && x.ExpirationTime > now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Authenticated, true)
                .SetProperty(x => x.AuthenticatedTime, now), ct);
        if (consumed != 1)
            return false;

        var key = await db.Set<AuthKey>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Id == captchaId)
            .Select(x => x.Key)
            .SingleAsync(ct);

        return FixedTimeEquals(key, code);
    }

    private static bool FixedTimeEquals(string expected, string actual)
        => actual != null
           && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(actual));
}
