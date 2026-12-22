using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Invoices.Events;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Invoices.Commands.UpdateInvoice;

public class UpdateInvoiceCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ISender mediator,
    ICurrentUserService currentUserService,
    ICurrentTenantService tenantService
    ) : IRequestHandler<UpdateInvoiceCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateInvoiceCommand request, CancellationToken ct)
    {
        var user = await uow.Users
            .Where(x => x.Id == currentUserService.UserId)
            .Select(x => new
            {
                FullName = $"{x.FirstName} {x.LastName}"
            }).SingleAsync(ct);

        // APP-303: an invoice has items, and its total is always computed from them (never the client's SumPrice).
        if (request.InvoiceDetails == null || request.InvoiceDetails.Count == 0)
        {
            return Result<long>.Invalid("فاکتور باید حداقل یک قلم داشته باشد");
        }

        if (request.InvoiceDetails.Any(x => x.Count == 0))
        {
            return Result<long>.Failed("لطفا تعداد تمامی اقلام فاکتور را مشخص کنید");
        }

        if (request.InvoiceDetails.Any(x => x.Price == 0))
        {
            return Result<long>.Failed("لطفا قیمت فروش تمامی اقلام فاکتور را مشخص کنید");
        }

        var invoice = await uow.Invoices
            .Include(x => x.InvoiceDetails)
            .Include(x => x.InvoiceChanges)
            .Include(x => x.Payments)
            .Where(x => x.Id == request.Id)
            .FirstOrDefaultAsync(ct);

        if (invoice == null)
        {
            return Result<long>.NotFound("فاکتور یافت نشد!");
        }

        var family = await uow.Families
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile,
                DebitPrice = x.Transactions.Sum(y => y.BedPrice - y.BesPrice)
            }).FirstOrDefaultAsync(ct);
        if (family == null)
        {
            return Result<long>.NotFound("خانواده یافت نشد!");
        }

        // APP-304: the ledger rows move with the invoice (refused when real payments are linked). The project of an
        // invoice is fixed at creation; request.ProjectId is ignored on update.
        // Finance V3: money allocated to the invoice belongs to its customer — it never moves to another family.
        if (request.FamilyId != invoice.FamilyId && await uow.PaymentAllocations.AnyAsync(x => x.InvoiceId == invoice.Id, ct))
        {
            return Result<long>.Conflict("برای این فاکتور پرداخت ثبت شده است؛ تغییر خانواده امکان‌پذیر نیست");
        }
        var familyChange = invoice.ChangeFamily(request.FamilyId);
        if (familyChange != null)
        {
            return Result<long>.Conflict(familyChange);
        }
        invoice.Date = new PersianDate(request.Date).Date;
        invoice.DetailCount = request.DetailCount;
        invoice.DiscountPercent = request.DiscountPercent;
        invoice.DiscountPrice = request.DiscountPrice;
        invoice.Description = request.Desc;
        invoice.IsArchive = request.IsArchive;
        invoice.Guid = Guid.NewGuid();

        invoice.InvoiceDetails = new List<InvoiceDetail>();
        foreach (var detail in request.InvoiceDetails)
        {
            var invoiceDetail = detail.ToDomain(invoice);
            invoice.InvoiceDetails.Add(invoiceDetail);
        }

        invoice.SumPrice = invoice.InvoiceDetails.Sum(x => x.SumPrice);

        invoice.SumDiscount = InvoiceDiscountPolicy.DiscountAmount(invoice.SumPrice, request.DiscountPercent, request.DiscountPrice);

        // SEC-F01: one policy for percent and absolute discounts, checked against the computed total.
        var maxAllowedPercent = 100m;
        var isAdmin = currentUserService.Role == Domain.Enums.Roles.Admin;
        if (!isAdmin && InvoiceDiscountPolicy.DiscountAmount(invoice.SumPrice, request.DiscountPercent, request.DiscountPrice) > 0)
        {
            var allowance = await InvoiceDiscountPolicy.MaxAllowedPercentAsync(uow, currentUserService.UserRoleId, invoice.ProjectId, ct);
            if (!allowance.Success)
                return allowance.Failed<long>();
            maxAllowedPercent = allowance.Data;
        }
        var discountCheck = InvoiceDiscountPolicy.Check(invoice.SumPrice, request.DiscountPercent, request.DiscountPrice, isAdmin, maxAllowedPercent);
        if (!discountCheck.Success)
            return discountCheck.Failed<long>();

        var tenantId = tenantService.CurrentTenant.TenantId;
        byte taxPercent = 0;
        if (request.SetTaxPercent)
        {
            // Settings.aspx: 0 when invoice tax is switched off.
            taxPercent = await Studio.Application.Features.Settings.StudioSettings.StudioSettingsStore.EffectiveTaxPercentAsync(uow, tenantId, ct);
        }

        if (taxPercent > 0)
        {
            var priceForTax = invoice.SumPrice - invoice.SumDiscount;
            var taxPrice = (priceForTax * taxPercent) / 100;

            invoice.TaxPrice = taxPrice;
            invoice.TaxPercent = taxPercent;
        }
        else
        {
            invoice.TaxPrice = 0;
            invoice.TaxPercent = 0;
        }
        var miladiDate = DateTime.Now;
        var shamsiDate = miladiDate.ToShamsi();

        invoice.InvoiceChanges.Add(new InvoiceChange
        {
            ChangeText = $"ویرایش فاکتور توسط {user.FullName}"
        });

        var isToman = await mediator.Send(new GetSettingQuery(SettingKeys.IsToman), ct);
        string priceUnit = isToman == "1" ? "IRT" : "IRR";

        var payRegardInvoicePrice = invoice.Payments.Single(x => x.PayRegard == PayRegards.InvoicePrice);
        var payRegardInvoiceDiscount = invoice.Payments.SingleOrDefault(x => x.PayRegard == PayRegards.InvoiceDiscount);

        payRegardInvoicePrice.BedPrice = invoice.SumPriceWithTax;
        payRegardInvoicePrice.PriceUnit = priceUnit;


        if (payRegardInvoiceDiscount == null && invoice.SumDiscount > 0)
        {
            payRegardInvoiceDiscount = new Transaction
            {
                BedPrice = 0,
                BesPrice = invoice.SumDiscount,
                PayRegard = PayRegards.InvoiceDiscount,
                Description = "بابت تخفیف فاکتور",
                MiladiDate = miladiDate,
                Date = shamsiDate,
                Invoice = invoice,
                FamilyId = invoice.FamilyId,
                PriceUnit = priceUnit
            };
            invoice.Payments.Add(payRegardInvoiceDiscount);
        }
        else if (payRegardInvoiceDiscount != null)
        {
            if (invoice.SumDiscount == 0)
            {
                uow.Transactions.Remove(payRegardInvoiceDiscount);
            }
            else
            {
                payRegardInvoiceDiscount.BesPrice = invoice.SumDiscount;
                payRegardInvoiceDiscount.PriceUnit = priceUnit;
            }
        }

        string baseUrl = tenantService.CurrentTenant.Domain;

        invoice.AddDomainEvent(new CreateOrUpdateInvoiceEvent
        {
            InvoiceId = invoice.Id,
            Date = invoice.Date,
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            InvoiceUrl = $"{baseUrl}/r?invoice={invoice.Guid}",
            IsCreate = false,
            ModPrice = family.DebitPrice.ToFinanPrice(),
            SumDiscount = invoice.SumDiscount.ToFinanPrice(),
            SumPrice = invoice.SumPrice.ToFinanPrice()
        });

        // Finance V3: if the new payable is below what was paid on the invoice, the surplus moves to the project's oldest
        // unpaid invoices, else to the payer's free credit — in one transaction under the customer's lock.
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            var session = await Finance.FinanceSession.OpenAsync(uow, tenantId, invoice.FamilyId, tct);
            var newPayable = decimal.Truncate(invoice.SumPriceWithTax) - decimal.Truncate(invoice.SumDiscount);
            await session.ReleaseInvoiceSurplusAsync(invoice.Id, newPayable, "ویرایش فاکتور", tct);
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (!result.Success)
        {
            invoice.ClearDomainEvents();
            return Result<long>.Failed(result.Message);
        }

        await domainEventDispatcher.DispatchEventsAsync(invoice.DomainEvents, ct);
        invoice.ClearDomainEvents();

        return Result<long>.Ok(invoice.Id);
    }
}
