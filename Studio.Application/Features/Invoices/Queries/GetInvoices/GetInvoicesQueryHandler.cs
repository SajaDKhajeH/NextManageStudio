using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Invoices.Queries.GetInvoices;

public class GetInvoicesQueryHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<GetInvoicesQuery, PaginatedResultDto<InvoiceDto>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<PaginatedResultDto<InvoiceDto>> Handle(GetInvoicesQuery request, CancellationToken cancellationToken = default)
    {
        var fromDate = request.FromDate.ToEnglishNumber();
        var toDate = request.ToDate.ToEnglishNumber();
        // var factorStatus = await _uow.Data.SelectByTypeId(DefaultDataIDs.DataType_FactorStatus).ToListAsync(cancellationToken);

        // دریافت اطلاعات فاکتورها
        var factorsQuery = _uow.Invoices
        .AsQueryable();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            factorsQuery = factorsQuery.Where(f =>
            f.Family.Title.Contains(request.SearchText));
        }

        if (!string.IsNullOrEmpty(fromDate) && !string.IsNullOrEmpty(toDate))
        {
            factorsQuery = factorsQuery.Where(f =>
            f.Date.CompareTo(fromDate) >= 0 &&
            f.Date.CompareTo(toDate) <= 0);
        }

        //if (request.CauserId.HasValue)
        //{
        //    factorsQuery = factorsQuery.Where(f =>
        //    f.CauserId == request.CauserId.Value);
        //}

        //if (request.RoleId.HasValue && request.RoleId.Value == DefaultDataIDs.Role_Designer)
        //{
        //    // محدود کردن براساس نقش "Designer"
        //    factorsQuery = factorsQuery.Where(f =>
        //    f.StatusId == DefaultDataIDs.FactorStatus_ReadyForDesign ||
        //    f.DesignerId == LoginedUser.Id);
        //}
        //else if (request.RoleId.HasValue && request.RoleId.Value == DefaultDataIDs.Role_DesignSupervisor)
        //{
        //    // محدود کردن براساس نقش "Design Supervisor"
        //    var designers = await _uow.Personnel.ByRole(DefaultDataIDs.Role_Designer).ToListAsync(cancellationToken);
        //    factorsQuery = factorsQuery.Where(f =>
        //    f.StatusId == DefaultDataIDs.FactorStatus_ReadyForDesign ||
        //    f.DesignerId == LoginedUser.Id ||
        //    designers.Any(d => d.P_Id == f.DesignerId));
        //}

        // صفحه‌بندی داده‌ها
        var totalCount = await factorsQuery.CountAsync();
        var items = await factorsQuery
        .OrderByDescending(f => f.IsForceDesign) // ترتیب براساس طراحی فورس
        //.ThenBy(f => f.LastChange.CreationTime)           // سپس براساس تاریخ آخرین تغییر
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(x => new InvoiceDto
        {
            Id = x.Id,
            FamilyId = x.FamilyId,
            FamilyTitle = x.Family.Title,
            InvoiceNumber = x.InvoiceNumber,
            StatusTitle = x.InvoiceStatus.Title,
            Photographer = x.Photographer == null ? "" : $"{x.Photographer.FirstName} {x.Photographer.LastName}",
            Designer = x.Designer == null ? "" : $"{x.Designer.FirstName} {x.Designer.LastName}",
            Date = x.Date,
            SumPrice = x.SumPrice,
            SumDiscount = x.SumDiscount,
            FinanStatus = x.Family.FinanStatus
        }).ToListAsync(cancellationToken);

        return new PaginatedResultDto<InvoiceDto>
        {
            Items = items,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}