using Studio.Domain.Entities;

namespace Studio.Application.Common.Interfaces;

/// <param name="Title">What the amounts belong to, in the words of the panel («فاکتورها»).</param>
/// <param name="Count">Records with an amount that the conversion changes.</param>
/// <param name="Inexact">Of those, the ones that have no exact value in the other unit (15 rial is 1.5 toman).</param>
public sealed record MoneyKind(string Title, int Count, int Inexact);

/// <summary>
/// The recorded amounts of one studio. Everything runs in the caller's transaction and names the studio itself, because the
/// caller is a platform admin on the domain of another studio.
/// </summary>
public interface IMoneyUnitStore
{
    /// <summary>The last change of the unit; null = it was never changed.</summary>
    Task<MoneyUnitChange> LastChangeAsync(int tenantId, CancellationToken ct);

    void Add(MoneyUnitChange change);

    /// <summary>
    /// Some rows carry the unit they were typed in and convert by themselves (staff pay, fees). Moves that mark to the new unit
    /// and leaves the number people see as it is. Payments already sent to the gateway keep theirs.
    /// </summary>
    Task RelabelAsync(int tenantId, bool toToman, CancellationToken ct);

    /// <summary>What a conversion would change. <paramref name="relabelled"/>: <see cref="RelabelAsync"/> already ran for this change.</summary>
    Task<List<MoneyKind>> CountAsync(int tenantId, bool toToman, bool relabelled, CancellationToken ct);

    /// <summary>Multiplies (to rial) or divides (to toman) every recorded amount by ten.</summary>
    Task ConvertAsync(int tenantId, bool toToman, bool relabelled, CancellationToken ct);

    /// <summary>A checksum of the amounts by title; two equal ones mean nothing was added, edited or removed in between.</summary>
    Task<Dictionary<string, string>> FingerprintAsync(int tenantId, CancellationToken ct);

    /// <summary>Ends every sign-in of the studio's staff and the texts with amounts that wait for a confirmation.</summary>
    Task ResetOpenScreensAsync(int tenantId, DateTime utcNow, CancellationToken ct);
}
