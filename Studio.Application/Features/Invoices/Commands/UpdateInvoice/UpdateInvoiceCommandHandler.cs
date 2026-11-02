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
            .SingleAsync(ct);

        if (invoice == null)
        {
            return Result<long>.Failed("فاکتور یافت نشد!");
        }

        if (request.DiscountPercent > 0)
        {
            #region CheckPermission
            if (currentUserService.Role != Domain.Enums.Roles.Admin)
            {
                if (invoice.ProjectId != null)
                {
                    var projectTypeIds = await uow.ProjectProjectTypes
                       .Where(x => x.ProjectId == invoice.ProjectId)
                       .Select(x => x.ProjectTypeId)
                       .ToListAsync(ct);

                    var userRoleId = currentUserService.UserRoleId;
                    var projectTypesHasAccess = await uow.DataPermissions
                        .AsNoTracking()
                        .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
                        .Select(x => new { x.RowId, x.CanView, x.DiscountPercent })
                        .ToListAsync(ct);

                    var projectTypeAccess = projectTypesHasAccess
                        .Where(x => projectTypeIds.Contains(x.RowId))
                        .ToList();

                    if (projectTypeAccess.Any(x => !x.CanView))
                    {
                        return Result<long>.Failed("شما مجوز ویرایش فاکتور برای این نوع پروژه را ندارید!");
                    }
                    var maxDiscountPercentAllowed = projectTypeAccess.Max(x => x.DiscountPercent) ?? 0;
                    if (request.DiscountPercent > maxDiscountPercentAllowed)
                    {
                        return Result<long>.Failed($"حداکثر اعمال تخفیف مجاز برای شما {maxDiscountPercentAllowed}% می باشد");
                    }
                }
            }
            #endregion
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


        invoice.FamilyId = request.FamilyId;
        invoice.Date = new PersianDate(request.Date).Date;
        invoice.SumPrice = request.SumPrice;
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

        if (invoice.InvoiceDetails.Any())
            invoice.SumPrice = invoice.InvoiceDetails.Sum(x => x.SumPrice);

        if (request.DiscountPercent > 0)
        {
            invoice.SumDiscount = invoice.SumPrice * request.DiscountPercent / 100;
        }
        else
        {
            invoice.SumDiscount = request.DiscountPrice;
        }

        var tenantId = tenantService.CurrentTenant.TenantId;
        byte taxPercent = 0;
        if (request.SetTaxPercent)
        {
            taxPercent = byte.Parse(await uow.Settings
                .Where(x => x.TenantId == tenantId)
                .Where(x => x.Key == SettingKeys.TaxPercent)
                .Select(x => x.Value)
                .FirstOrDefaultAsync(ct) ?? "0");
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

        var result = await uow.SaveChangesAsync(ct);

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
