namespace Studio.Application.Features.Tenants.Queries.GetLegacyPasswords;

/// <summary>
/// How many staff passwords are still stored in clear text, per tenant. The plain-text path of the password hasher can
/// be removed once this is empty on every server.
/// </summary>
public record GetLegacyPasswordsQuery : IRequest<Result<List<LegacyPasswordsDto>>>;

/// <summary>Counts only; never a user or a password.</summary>
public sealed record LegacyPasswordsDto(int TenantId, int Users, int ActiveUsers);

public class GetLegacyPasswordsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetLegacyPasswordsQuery, Result<List<LegacyPasswordsDto>>>
{
    /// <summary>Every Identity hash is longer; clear-text values were limited to 59 characters.</summary>
    internal const int ShortestHashLength = 68;

    public async Task<Result<List<LegacyPasswordsDto>>> Handle(GetLegacyPasswordsQuery request, CancellationToken ct)
    {
        // Platform report over all tenants, so the tenant (and soft-delete) filters are replaced by explicit ones.
        var rows = await uow.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => !x.Deleted && x.Password != "" && x.Password.Length < ShortestHashLength)
            .GroupBy(x => x.TenantId)
            .Select(g => new { TenantId = g.Key, Users = g.Count(), ActiveUsers = g.Count(x => x.Active) })
            .OrderBy(x => x.TenantId)
            .ToListAsync(ct);

        return Result<List<LegacyPasswordsDto>>.Ok(
            rows.Select(x => new LegacyPasswordsDto(x.TenantId, x.Users, x.ActiveUsers)).ToList());
    }
}
