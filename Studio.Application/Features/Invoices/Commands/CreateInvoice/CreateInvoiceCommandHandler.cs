using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Invoices.Events;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;
using System.Text;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ISender mediator,
    ICurrentUserService currentUserService,
    ICurrentTenantService tenantService)
    : IRequestHandler<CreateInvoiceCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateInvoiceCommand request, CancellationToken ct)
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
            }).SingleAsync(ct);


        var invoice = request.ToDomain();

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
            var allowance = await InvoiceDiscountPolicy.MaxAllowedPercentAsync(uow, currentUserService.UserRoleId, request.ProjectId, ct);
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

        var miladiDate = DateTime.Now;
        var shamsiDate = miladiDate.ToShamsi();

        invoice.InvoiceChanges = new List<InvoiceChange>()
        {
            new InvoiceChange
            {
                ChangeText = $"ثبت فاکتور توسط {user.FullName}",
                Invoice = invoice
            }
        };

        invoice.Payments = new List<Transaction>()
        {
            new Transaction
            {
                BedPrice = invoice.SumPriceWithTax,
                BesPrice = 0,

                PayRegard = PayRegards.InvoicePrice,
                Description = "بابت مبلغ فاکتور"
            }
        };

        if (invoice.SumDiscount > 0)
        {
            StringBuilder discountDescBuilder = new StringBuilder();
            discountDescBuilder.Append("بابت تخفیف فاکتور");

            if (request.DiscountPercent > 0)
                discountDescBuilder.Append($" درصد تخفیف:{request.DiscountPercent}%");

            if (request.DiscountPrice > 0)
                discountDescBuilder.Append($" مبلغ تخفیف:{request.DiscountPercent}");

            invoice.Payments.Add(new Transaction
            {
                BedPrice = 0,
                BesPrice = invoice.SumDiscount,

                PayRegard = PayRegards.InvoiceDiscount,
                Description =
                    $"بابت تخفیف فاکتور{(request.DiscountPercent > 0 ? $" درصد تخفیف:{request.DiscountPercent}%" : "")}"
            });
        }

        var isToman = await mediator.Send(new GetSettingQuery(SettingKeys.IsToman), ct);
        string priceUnit = isToman == "1" ? "IRT" : "IRR";

        foreach (var payment in invoice.Payments)
        {
            payment.MiladiDate = miladiDate;
            payment.Date = shamsiDate;
            payment.Invoice = invoice;
            payment.FamilyId = invoice.FamilyId;
            payment.PriceUnit = priceUnit;
        }

        // Finance V3: the project must be the customer's own (money of this customer is allocated to it).
        if (request.ProjectId is > 0 && !await uow.Projects.AnyAsync(x => x.Id == request.ProjectId && x.FamilyId == request.FamilyId, ct))
            return Result<long>.Invalid("پروژه این فاکتور متعلق به این مشتری نیست");

        // PERSIST-02: number + insert in one transaction under the per-tenant numbering lock.
        var result = await uow.ExecuteInTransactionAsync(async txCt =>
        {
            await InvoiceNumbering.AssignAsync(uow, invoice, tenantService.CurrentTenant.TenantId, txCt);
            uow.Invoices.Add(invoice);

            // Finance V3: credits picked in «اعتبار قابل استفاده», under the customer's lock (after the numbering lock).
            var picks = (request.ApplyCredits ?? []).Where(x => x != null).Select(x => (x.PaymentId, x.Amount)).ToList();
            if (picks.Count > 0)
            {
                var session = await Finance.FinanceSession.OpenAsync(uow, tenantService.CurrentTenant.TenantId, invoice.FamilyId, txCt);
                var payable = decimal.Truncate(invoice.SumPriceWithTax) - decimal.Truncate(invoice.SumDiscount);
                var applied = session.ApplyCreditsToNewInvoice(invoice, payable, picks);
                if (!applied.Success)
                    return (Result)applied;
            }
            return await uow.SaveChangesAsync(txCt);
        }, ct);

        if (!result.Success)
        {
            invoice.ClearDomainEvents();
            return Result<long>.Failed(result.Message);
        }

        string baseUrl = tenantService.CurrentTenant.Domain;

        var eventChange = new CreateOrUpdateInvoiceEvent
        {
            InvoiceId = invoice.Id,
            Date = invoice.Date,
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            IsCreate = true,
            ModPrice = family.DebitPrice.ToFinanPrice(),
            SumDiscount = invoice.SumDiscount.ToFinanPrice(),
            SumPrice = invoice.SumPrice.ToFinanPrice()
        };
        invoice.AddDomainEvent(eventChange);

        eventChange.InvoiceUrl = $"{baseUrl}/r?invoice={invoice.Guid}";

        await domainEventDispatcher.DispatchEventsAsync(invoice.DomainEvents, ct);
        invoice.ClearDomainEvents();

        return Result<long>.Ok(invoice.Id);
    }
}