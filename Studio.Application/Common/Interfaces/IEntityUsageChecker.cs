namespace Studio.Application.Common.Interfaces;

/// <summary>
/// "Is this row still referenced?" derived from the persistence model (APP-403): every foreign key that points at
/// <typeparamref name="TPrincipal"/> is checked, so a new relationship is covered without touching the caller.
/// Only live rows count (query filters apply: soft-deleted and other tenants' rows are ignored).
/// </summary>
public interface IEntityUsageChecker
{
    /// <param name="ignoredDependents">Dependent types that belong to the principal and go with it (e.g. its overrides).</param>
    Task<bool> IsReferencedAsync<TPrincipal>(long id, IReadOnlyCollection<Type> ignoredDependents, CancellationToken ct)
        where TPrincipal : class;
}
