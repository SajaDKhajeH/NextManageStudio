using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Products.Queries.GetSetting;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;
using System.Text;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler(
    IStudioUnitOfWork uow,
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
                //x.MaxDiscountPriceAllow,
                FullName = $"{x.FirstName} {x.LastName}"
            }).SingleAsync(ct);

        if (request.DiscountPercent > 0)
        {
            #region CheckPermission
            if (currentUserService.Role != Domain.Enums.Roles.Admin)
            {
                if (request.ProjectId != null)
                {
                    var projectTypeId = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Select(x => x.ProjectTypeId)
                    .SingleAsync(ct);

                    var userRoleId = currentUserService.UserRoleId;
                    var projectTypesHasAccess = await uow.DataPermissions
                        .AsNoTracking()
                        .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
                        .Select(x => new { x.RowId, x.CanView, x.DiscountPercent })
                        .ToListAsync(ct);

                    var projectTypeAccess = projectTypesHasAccess
                        .Where(x => x.RowId == projectTypeId)
                        .Single();

                    if (!projectTypeAccess.CanView)
                    {
                        return Result<long>.Failed("شما مجوز ثبت فاکتور برای این نوع پروژه را ندارید!");
                    }
                    var maxDiscountPercentAllowed = projectTypeAccess.DiscountPercent ?? 0;
                    if (request.DiscountPercent > maxDiscountPercentAllowed)
                    {
                        return Result<long>.Failed($"حداکثر اعمال تخفیف مجاز برای شما {maxDiscountPercentAllowed}% می باشد");
                    }
                }
            }
            #endregion
        }

        //if (request.SumDiscount > 0)
        //{
        //    if (request.SumDiscount > (user.MaxDiscountPriceAllow ?? 0))
        //    {
        //        return Result<long>.Failed("امکان ثبت تخفیف بیش از مبلغ مشخص شده برای شما وجود ندارد");
        //    }
        //}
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
                x.MotherId
            }).SingleAsync(ct);



        var invoice = request.ToDomain();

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

        var taxPercent = byte.Parse(await uow.Settings
            .Where(x => x.TenantId == tenantService.CurrentTenant.TenantId && x.Key == SettingKeys.TaxPercent)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) ?? "0");

        if (taxPercent > 0)
        {
            var priceForTax = invoice.SumPrice - invoice.SumDiscount;
            var taxPrice = (priceForTax * taxPercent) / 100;

            invoice.TaxPrice = taxPrice;
            invoice.TaxPercent = taxPercent;
        }

        var miladiDate = DateTime.UtcNow;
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
                Description = $"بابت تخفیف فاکتور{(request.DiscountPercent > 0 ? $" درصد تخفیف:{request.DiscountPercent}%" : "")}"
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

        uow.Invoices.Add(invoice);


        ////TODO::
        //var text = status.NotificationTemplate;
        ////text = text.Replace("{{عنوان خانواده}}", familyInfo.F_Title);
        ////text = text.Replace("{{مجموع فاکتور}}", factorInfo.F_SumPrice.ShowPrice(TextAfterPrice));
        ////text = text.Replace("{{مجموع تخفیف}}", (factorInfo.F_SumDiscountPrice == null || factorInfo.F_SumDiscountPrice == 0 ? "---" : factorInfo.F_SumDiscountPrice.Value.ShowPrice(TextAfterPrice)));
        ////text = text.Replace("{{مانده حساب}}", (factorInfo.ModPrice == 0 ? "---" : factorInfo.ModPrice.ShowPrice(TextAfterPrice)));
        ////text = text.Replace("{{لینک فاکتور}}", FactorLink);
        //var notification = new Notification
        //{
        //    Text = text,
        //    SentAt = DateTime.UtcNow,

        //    IsSms = true,
        //    IsEmail = false
        //};
        //if (status.SendToFather && family.FatherId.HasValue)
        //{
        //    var fatherNotif = notification.Clone();
        //    fatherNotif.PersonId = family.FatherId.Value;
        //    uow.Notifications.Add(fatherNotif);
        //}
        //if (status.SendToMother && family.MotherId.HasValue)
        //{
        //    var motherNotif = notification.Clone();
        //    motherNotif.PersonId = family.MotherId.Value;
        //    uow.Notifications.Add(motherNotif);
        //}


        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
            return Result<long>.Failed(result.Message);

        return Result<long>.Ok(invoice.Id);
    }
}