using Studio.Application.Features.CustomerBalances;

namespace Studio.Application.Features.Tenants.Queries.GetTenant;

public record GetTenantQuery(int Id) : IRequest<Result<TenantDetailsDto>>;

/// <summary>Everything the edit form needs; deliberately without the API key.</summary>
public sealed record TenantDetailsDto(
    int Id, string FullName, string Mobile, string DomainName, string BusinessName, string WebsiteUrl,
    string Tel, string Address, string PostalCode, string State, string City, bool IsActive, string BookingUrl,
    string BirthDate, bool IsToman);

public class GetTenantQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetTenantQuery, Result<TenantDetailsDto>>
{
    public async Task<Result<TenantDetailsDto>> Handle(GetTenantQuery request, CancellationToken ct)
    {
        var tenant = await uow.Tenants
            .Where(x => x.Id == request.Id)
            .Select(x => new TenantDetailsDto(x.Id, x.FullName, x.Mobile, x.DomainName, x.BusinessName, x.WebsiteUrl,
                x.Tel, x.Address, x.PostalCode, x.State, x.City, x.Active, x.BookingUrl,
                TenantBirthDate.Format(x.BirthDate), false))
            .FirstOrDefaultAsync(ct);

        if (tenant is null)
            return Result<TenantDetailsDto>.NotFound("مشتری یافت نشد");

        // The settings of the studio asked for, not of the one the admin is signed in through.
        uow.UseTenant(tenant.Id);
        return Result<TenantDetailsDto>.Ok(tenant with { IsToman = await CustomerBalanceReader.IsTomanAsync(uow, tenant.Id, ct) });
    }
}
