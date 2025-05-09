using Microsoft.EntityFrameworkCore;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Invoices.Queries.GetInvoices;

public class GetInvoicesQueryHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<GetInvoicesQuery, PaginatedResultDto<InvoiceDto>>
{
    private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

    public async Task<PaginatedResultDto<InvoiceDto>> Handle(GetInvoicesQuery request, CancellationToken cancellationToken = default)
    {
        // تبدیل تاریخ‌ها به فرمت مناسب
        var fromDate = request.FromDate;
        var toDate = request.ToDate;
       // var factorStatus = await _uow.Data.SelectByTypeId(DefaultDataIDs.DataType_FactorStatus).ToListAsync(cancellationToken);

        // دریافت اطلاعات فاکتورها
        var factorsQuery = _uow.Invoices
        .AsQueryable();

        if (!string.IsNullOrEmpty(request.SearchTerm))
        {
            factorsQuery = factorsQuery.Where(f =>
            f.Family.Title.Contains(request.SearchTerm));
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
        .Select(f => new InvoiceDto
        {
            FactorId = f.Id,
            FamilyTitle = f.Family.Title,
            FactorDate = f.Date,
            //ModPrice = f.ModPrice ?? 0,
            ForceDesign = f.IsForceDesign ,
            DesignerId = f.DesignerId,
            //DesignerName = _uow.Users.FirstOrDefault(p => p.Id == f.DesignerId).FirstName + _uow.Users.FirstOrDefault(p => p.Id == f.DesignerId).LastName,
            //StatusTitle = factorStatus.FirstOrDefault(s => s.D_ID == f.StatusId)?.D_Title ?? "Unknown",
            //StatusPriority = factorStatus.FirstOrDefault(s => s.D_ID == f.StatusId)?.D_Priority ?? 0
        })
        .ToListAsync(cancellationToken);

        // بازگشت پاسخ صفحه‌بندی شده
        return new PaginatedResultDto<InvoiceDto>
        {
            Items = items,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}