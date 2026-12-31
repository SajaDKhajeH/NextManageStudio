using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerBalances;

namespace Studio.Application.Features.Tenants.MoneyUnit;

/// <param name="Version">Another value than the one a browser remembers = whatever it kept with amounts is out of date.</param>
public sealed record MoneyUnitDto(bool IsToman, string Version);

/// <summary>The unit of the signed-in studio.</summary>
public record GetMoneyUnitQuery : IRequest<MoneyUnitDto>;

public class GetMoneyUnitQueryHandler(IStudioUnitOfWork uow, IMoneyUnitStore store, ICurrentTenantService tenant)
    : IRequestHandler<GetMoneyUnitQuery, MoneyUnitDto>
{
    public async Task<MoneyUnitDto> Handle(GetMoneyUnitQuery request, CancellationToken ct)
    {
        var id = tenant.CurrentTenant.TenantId;
        var last = await store.LastChangeAsync(id, ct);
        return new MoneyUnitDto(await CustomerBalanceReader.IsTomanAsync(uow, id, ct),
            last is null ? "0" : $"{last.Id}{(last.ConvertedAtUtc is null ? "" : "c")}");
    }
}
