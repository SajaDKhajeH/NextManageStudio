using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Invoices.Commands.UpdateInvoice;

public class UpdateInvoiceCommandHandler(IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
     ICurrentTenantService tenantService)
    : IRequestHandler<UpdateInvoiceCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(UpdateInvoiceCommand request, CancellationToken cancellationToken = default)
    {
        var user = await uow.Users
            .Where(x => x.Id == currentUserService.UserId)
            .Select(x => new
            {
                x.MaxDiscountPriceAllow,
                FullName = $"{x.FirstName} {x.LastName}"
            }).SingleAsync(cancellationToken);
        if (request.SumDiscount > 0)
        {
            if (request.SumDiscount > (user.MaxDiscountPriceAllow ?? 0))
            {
                return Result<Guid>.Failed("امکان ثبت تخفیف بیش از مبلغ مشخص شده برای شما وجود ندارد");
            }
        }
        if (request.InvoiceDetails.Any(x => x.Count == 0))
        {
            return Result<Guid>.Failed("لطفا تعداد تمامی اقلام فاکتور را مشخص کنید");
        }

        if (request.InvoiceDetails.Any(x => x.Price == 0))
        {
            return Result<Guid>.Failed("لطفا قیمت فروش تمامی اقلام فاکتور را مشخص کنید");
        }

        var family = await uow.Families
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId
            }).SingleAsync(cancellationToken);

        var invoice = await uow.Invoices
            .Include(x => x.InvoiceDetails)
            .Include(x => x.InvoiceChanges)
            .Where(x => x.Id == request.Id)
            .SingleAsync(cancellationToken);

        invoice.FamilyId = request.FamilyId;
        invoice.Date = new PersianDate(request.Date).Date;
        invoice.SumPrice = request.SumPrice;
        invoice.SumDiscount = request.SumDiscount;
        invoice.PaidPrice = request.PaidPrice;
        invoice.DetailCount = request.DetailCount;
        //invoice.DiscountPercent = request.DiscountPercent;
        invoice.Description = request.Desc;
        invoice.IsArchive = request.IsArchive;

        invoice.InvoiceDetails = new List<InvoiceDetail>();
        foreach (var detail in request.InvoiceDetails)
        {
            var invoiceDetail = new InvoiceDetail
            {
                Invoice = invoice,
                ProductId = detail.ProductId,
                Price = detail.Price,
                Count = detail.Count,
                SumPrice = detail.Price * detail.Count,
                Description = detail.Desc,
                BuyPrice = detail.BuyPrice
            };

            invoice.InvoiceDetails.Add(invoiceDetail);
        }

        if (invoice.InvoiceDetails.Any())
            invoice.SumPrice = invoice.InvoiceDetails.Sum(x => x.SumPrice);

        var taxPercent = byte.Parse(await uow.Settings
           .Where(x => x.TenantId == tenantService.CurrentTenant.TenantId && x.Key == SettingKeys.TaxPercent)
           .Select(x => x.Value)
           .FirstOrDefaultAsync(cancellationToken) ?? "0");

        if (taxPercent > 0)
        {
            var priceForTax = invoice.SumPrice - invoice.SumDiscount;
            var taxPrice = (priceForTax * taxPercent) / 100;

            invoice.TaxPrice = taxPrice;
            invoice.TaxPercent = taxPercent;
        }

        invoice.InvoiceChanges.Add(new InvoiceChange
        {
            ChangeText = $"ویرایش فاکتور توسط {user.FullName}",
            CreationTime = DateTime.UtcNow,
            CreatedById = currentUserService.UserId
        });
        uow.Invoices.Update(invoice);


        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result<Guid>.Failed(result.Message);

        return Result<Guid>.Ok(invoice.Id);
    }
}
