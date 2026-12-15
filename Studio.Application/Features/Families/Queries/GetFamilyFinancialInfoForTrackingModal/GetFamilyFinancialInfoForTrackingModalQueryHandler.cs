using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerBalances;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Queries.GetFamilyFinancialInfoForTrackingModal;

public class GetFamilyFinancialInfoForTrackingModalQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetFamilyFinancialInfoForTrackingModalQuery, Result<FamilyFinancialInfoForTrackingDto>>
{
    public async Task<Result<FamilyFinancialInfoForTrackingDto>> Handle(GetFamilyFinancialInfoForTrackingModalQuery request, CancellationToken ct)
    {
        if (!long.TryParse(request.familyId, out var familyId) || familyId <= 0)
            return Result<FamilyFinancialInfoForTrackingDto>.Failed("شناسه خانواده معتبر نیست");

        var familyExists = await uow.Families.AnyAsync(x => x.Id == familyId, ct);
        if (!familyExists)
            return Result<FamilyFinancialInfoForTrackingDto>.Failed("خانواده یافت نشد");

        var invoiceCount = await uow.Invoices.CountAsync(x => x.FamilyId == familyId && !x.IsArchive, ct);
        var totalInvoices = await uow.Invoices
            .Where(x => x.FamilyId == familyId && !x.IsArchive)
            .SumAsync(x => (decimal?)(x.SumPrice + x.TaxPrice), ct) ?? 0m;
        var totalDiscount = await uow.Invoices
            .Where(x => x.FamilyId == familyId && !x.IsArchive)
            .SumAsync(x => (decimal?)x.SumDiscount, ct) ?? 0m;

        PayRegards[] paymentRegards = [PayRegards.CustomerPay, PayRegards.ScheduleDeposit];
        var totalPayment = await uow.Transactions
            .Where(x => x.FamilyId == familyId && paymentRegards.Contains(x.PayRegard))
            .SumAsync(x => (decimal?)(x.BedPrice == 0 ? x.BesPrice : x.BedPrice), ct) ?? 0m;

        var remaining = totalInvoices - totalDiscount - totalPayment;
        var currency = CustomerBalanceRules.CurrencyLabel(
            await CustomerBalanceReader.IsTomanAsync(uow, tenantService.CurrentTenant.TenantId, ct));

        return Result<FamilyFinancialInfoForTrackingDto>.Ok(new FamilyFinancialInfoForTrackingDto
        {
            InvoiceCount = $"{invoiceCount.ToString().ToPersianNumber()} فاکتور",
            TotalInvoices = totalInvoices.ToPersianPrice(currency),
            TotalDiscount = totalDiscount.ToPersianPrice(currency),
            TotalGift = 0m.ToPersianPrice(currency),
            TotalPayment = totalPayment.ToPersianPrice(currency),
            RemainingBalance = remaining.ToPersianPrice(currency),
            FinancialStatus = remaining == 0 ? "تسویه" : (remaining > 0 ? "بدهکار" : "بستانکار")
        });
    }
}
