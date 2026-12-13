using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerBalances;

#region Search

/// <summary><c>POST /CustomerBalance/Search</c> (read-only): one page of debtors/creditors plus the totals of ALL filtered rows.</summary>
public class SearchCustomerBalancesQuery : CustomerBalanceFilter, IRequest<Result<CustomerBalanceListDto>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class SearchCustomerBalancesQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser)
    : IRequestHandler<SearchCustomerBalancesQuery, Result<CustomerBalanceListDto>>
{
    private static readonly int[] PageSizes = [10, 20, 50, 100];

    public async Task<Result<CustomerBalanceListDto>> Handle(SearchCustomerBalancesQuery request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Result<CustomerBalanceListDto>.Forbidden(CustomerBalanceAccess.ForbiddenMessage);
        if (request.Page < 1 || request.Page > 100_000 || !PageSizes.Contains(request.PageSize))
            return Result<CustomerBalanceListDto>.Invalid("صفحه‌بندی نامعتبر است");
        var criteria = CustomerBalanceRules.Validate(request);
        if (!criteria.Success)
            return criteria.Failed<CustomerBalanceListDto>();

        var tenantId = tenantService.CurrentTenant.TenantId;
        var query = CustomerBalanceReader.Query(uow, criteria.Data);
        var summary = await CustomerBalanceReader.SummaryAsync(query, ct);
        var page = await CustomerBalanceReader.Ordered(query, criteria.Data.Sort)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync(ct);
        var items = await CustomerBalanceReader.BuildRowsAsync(uow, page, true, ct);

        return Result<CustomerBalanceListDto>.Ok(new CustomerBalanceListDto
        {
            Currency = CustomerBalanceRules.CurrencyLabel(await CustomerBalanceReader.IsTomanAsync(uow, tenantId, ct)),
            AsOfShamsi = DateTime.Now.ToShamsiWithTime().Replace('-', ' '),
            TotalCount = summary.DebtorCount + summary.CreditorCount,
            Summary = summary,
            Permissions = new CustomerBalancePermissionsDto { CanSendDebtSms = true },
            Items = items
        });
    }
}

#endregion

#region Get

public class CustomerBalanceDetailDto { public string Currency { get; set; } public CustomerBalanceRowDto Item { get; set; } }

/// <summary><c>GET /CustomerBalance/Get?familyId=</c>: the fresh row before a financial operation opens.</summary>
public class GetCustomerBalanceQuery : IRequest<Result<CustomerBalanceDetailDto>>
{
    public long FamilyId { get; set; }
}

public class GetCustomerBalanceQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser)
    : IRequestHandler<GetCustomerBalanceQuery, Result<CustomerBalanceDetailDto>>
{
    public async Task<Result<CustomerBalanceDetailDto>> Handle(GetCustomerBalanceQuery request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Result<CustomerBalanceDetailDto>.Forbidden(CustomerBalanceAccess.ForbiddenMessage);
        if (request.FamilyId <= 0)
            return Result<CustomerBalanceDetailDto>.Invalid("مشتری نامعتبر است");
        var criteria = CustomerBalanceRules.Validate(new CustomerBalanceFilter { FamilyId = request.FamilyId });
        var row = await CustomerBalanceReader.Query(uow, criteria.Data).ToListAsync(ct);
        if (row.Count == 0)
            return Result<CustomerBalanceDetailDto>.NotFound("این مشتری دیگر بدهکار یا بستانکار نیست یا یافت نشد");
        var items = await CustomerBalanceReader.BuildRowsAsync(uow, row, true, ct);
        var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenantService.CurrentTenant.TenantId, ct);
        return Result<CustomerBalanceDetailDto>.Ok(new CustomerBalanceDetailDto
        {
            Currency = CustomerBalanceRules.CurrencyLabel(isToman),
            Item = items[0]
        });
    }
}

#endregion

#region Select

public class CustomerBalanceSelectionDto { public List<long> FamilyIds { get; set; } = []; public int TotalCount { get; set; } }

/// <summary><c>POST /CustomerBalance/Select</c> (read-only): every family id of the filter, or a rejection above the cap.</summary>
public class SelectCustomerBalancesQuery : CustomerBalanceFilter, IRequest<Result<CustomerBalanceSelectionDto>>
{
}

public class SelectCustomerBalancesQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<SelectCustomerBalancesQuery, Result<CustomerBalanceSelectionDto>>
{
    public async Task<Result<CustomerBalanceSelectionDto>> Handle(SelectCustomerBalancesQuery request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Result<CustomerBalanceSelectionDto>.Forbidden(CustomerBalanceAccess.ForbiddenMessage);
        var criteria = CustomerBalanceRules.Validate(request);
        if (!criteria.Success)
            return criteria.Failed<CustomerBalanceSelectionDto>();
        var ids = await CustomerBalanceReader.Query(uow, criteria.Data).OrderBy(x => x.FamilyId).Select(x => x.FamilyId)
            .Take(CustomerBalanceRules.MaxSelection + 1).ToListAsync(ct);
        if (ids.Count > CustomerBalanceRules.MaxSelection)
            return Result<CustomerBalanceSelectionDto>.Invalid(
                $"تعداد نتایج بیش از {CustomerBalanceRules.MaxSelection} مشتری است؛ فیلتر را محدودتر کنید");
        return Result<CustomerBalanceSelectionDto>.Ok(new CustomerBalanceSelectionDto { FamilyIds = ids, TotalCount = ids.Count });
    }
}

#endregion

#region Customers (exact-customer filter lookup)

public class BalanceCustomerLookupDto { public long Id { get; set; } public string Title { get; set; } public string Mobile { get; set; } }
public class BalanceCustomerLookupResultDto { public List<BalanceCustomerLookupDto> Items { get; set; } = []; }

/// <summary><c>GET /CustomerBalance/Customers?search=</c>: at most 20 families for the exact-customer filter.</summary>
public class SearchBalanceCustomersQuery : IRequest<Result<BalanceCustomerLookupResultDto>>
{
    public string Search { get; set; }
}

public class SearchBalanceCustomersQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<SearchBalanceCustomersQuery, Result<BalanceCustomerLookupResultDto>>
{
    public async Task<Result<BalanceCustomerLookupResultDto>> Handle(SearchBalanceCustomersQuery request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Result<BalanceCustomerLookupResultDto>.Forbidden(CustomerBalanceAccess.ForbiddenMessage);
        if (request.Search?.Length > CustomerBalanceRules.MaxSearchLength)
            return Result<BalanceCustomerLookupResultDto>.Invalid("متن جستجو بیش از حد طولانی است");
        var text = CustomerBalanceRules.NormalizeText(request.Search);
        if (text == null || text.Length < 2)
            return Result<BalanceCustomerLookupResultDto>.Ok(new BalanceCustomerLookupResultDto());
        var digits = text.Replace(" ", "").Replace("-", "").Replace("+", "");
        digits = digits.Length >= 3 && digits.All(char.IsAsciiDigit) ? digits.TrimStart('0') : null;
        if (string.IsNullOrEmpty(digits))
            digits = null;

        var items = await uow.Families.AsNoTracking()
            .Where(f => f.Title.Contains(text)
                || (f.Father.FirstName + " " + f.Father.LastName).Contains(text)
                || (f.Mother.FirstName + " " + f.Mother.LastName).Contains(text)
                || digits != null && (f.Father.Mobile.Contains(digits) || f.Mother.Mobile.Contains(digits)))
            .OrderBy(f => f.Title).ThenBy(f => f.Id).Take(20)
            .Select(f => new BalanceCustomerLookupDto { Id = f.Id, Title = f.Title, Mobile = f.Father.Mobile ?? f.Mother.Mobile })
            .ToListAsync(ct);
        return Result<BalanceCustomerLookupResultDto>.Ok(new BalanceCustomerLookupResultDto { Items = items });
    }
}

#endregion
