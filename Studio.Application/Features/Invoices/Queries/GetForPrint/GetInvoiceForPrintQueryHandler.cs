using Studio.Application.Common.Interfaces;
using Studio.Shared.Constants;
using static Studio.Application.Features.Invoices.Queries.GetForPrint.GetInvoiceForPrintDto;

namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public class GetInvoiceForPrintQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetInvoiceForPrintQuery, Result<GetInvoiceForPrintDto>>
{
    public async Task<Result<GetInvoiceForPrintDto>> Handle(GetInvoiceForPrintQuery request, CancellationToken ct)
    {
        if (request.Guid == Guid.Empty)
            return Result<GetInvoiceForPrintDto>.NotFound("فاکتور یافت نشد");

        // Tenant query filter applies (the tenant comes from the request origin); the Guid is the access key.
        var invoice = await uow.Invoices
            .AsNoTracking()
            .Where(x => x.Guid == request.Guid)
            .Select(x => new GetInvoiceForPrintDto
            {
                InvoiceNumber = x.InvoiceNumber,
                InvoiceDate = x.Date,
                SumPrice = x.SumPrice,
                DiscountPrice = x.SumDiscount,
                TaxPrice = x.TaxPrice,
                TaxPercent = x.TaxPercent,
                // Invoice.FinalPrice is computed in C#; spelled out so EF can translate it.
                FinalPrice = x.SumPrice + x.TaxPrice - x.SumDiscount,
                FamilyTitle = x.Family.Title,
                FamilyTel = x.Family.Tel,
                FamilyAddress = x.Family.Address,
                Date = x.Project == null ? "" : x.Project.ContractDate,
                ProjectStartDate = x.ProjectId == null ? "" : uow.ProjectTimes.Where(pt => pt.ProjectId == x.ProjectId).OrderByDescending(pt => pt.Id).Select(pt => pt.Date).FirstOrDefault(),
                FatherFirstName = x.Family.Father == null ? "" : x.Family.Father.FirstName,
                FatherLastName = x.Family.Father == null ? "" : x.Family.Father.LastName,
                FatherMobile = x.Family.Father == null ? "" : x.Family.Father.Mobile,
                MotherFirstName = x.Family.Mother == null ? "" : x.Family.Mother.FirstName,
                MotherLastName = x.Family.Mother == null ? "" : x.Family.Mother.LastName,
                MotherMobile = x.Family.Mother == null ? "" : x.Family.Mother.Mobile,
                ProjectTypeTitle = x.Project == null ? "" : string.Join(",", x.Project.ProjectProjectTypes.Select(p => p.ProjectType.Title)),
                Details = x.InvoiceDetails.OrderBy(d => d.Id).Select(y => new InvoiceDetailForPrint
                {
                    Count = y.Count,
                    Desc = y.Product == null ? "" : y.Product.Title,
                    Fee = y.Price,
                    Sum = y.SumPrice
                }).ToList()
            }).FirstOrDefaultAsync(ct);

        if (invoice == null)
            return Result<GetInvoiceForPrintDto>.NotFound("فاکتور یافت نشد");

        var tenantId = tenantService.CurrentTenant.TenantId;
        var isToman = await uow.Settings
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) == "1";
        invoice.CurrencyTitle = isToman ? "تومان" : "ریال";

        return Result<GetInvoiceForPrintDto>.Ok(invoice);
    }
}
