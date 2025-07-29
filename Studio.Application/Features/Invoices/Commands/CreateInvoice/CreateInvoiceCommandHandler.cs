using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandHandler(IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    ITenantService tenantService)
    : IRequestHandler<CreateInvoiceCommand, Result<Guid>>
{

    public async Task<Result<Guid>> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken = default)
    {
        if (request.Status != (int)Domain.Enums.InvoiceStatus.Incomplete)
        {
            if (request.InvoiceDetails.Count == 0)
            {
                return Result<Guid>.Failed("لطفاً اقلام فاکتور را مشخص کنید");
            }
        }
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
        if (request.InvoiceDetails.Any(x => x.IsGift && x.Count > 1))
        {
            return Result<Guid>.Failed("اقلام هدیه را نمی توانید بیش از یکی ثبت کنید");
        }
        var status = await uow.InvoiceStatuses.SingleAsync(x => x.Id == request.Status, cancellationToken);
        var family = await uow.Families
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId
            }).SingleAsync(cancellationToken);

     

        var invoice = new Invoice
        {
            FamilyId = request.FamilyId,
            Date = new PersianDate(request.Date).Date,
            SumPrice = request.SumPrice,
            SumDiscount = request.SumDiscount,
            PaidPrice = request.PaidPrice,
            DetailCount = request.DetailCount,
            //DiscountPercent = request.DiscountPercent,
            Description = request.Desc,
            IsForceDesign = request.IsForceDesign,
            TypePhotographyId = request.TypePhotographyId,
            PhotographerId = request.PhotographerId,
            DesignerId = request.DesignerId,
            IsGift = request.IsGift,
            IsArchive = request.IsArchive,
            Delivered = request.Delivered,
            NeedEditedPictures = request.NeedEditedPictures,
            InvoiceStatusId = request.Status,
            ProjectId = request.ProjectId
        };
        invoice.InvoiceDetails = new List<InvoiceDetail>();
        foreach (var detail in request.InvoiceDetails)
        {
            var invoiceDetail = new InvoiceDetail
            {
                Invoice = invoice,
                ProductId = detail.ProductId,
                Price = detail.Price,
                Count = detail.Count,
                ShotCount = detail.ShotCount,
                SumPrice = detail.Price * detail.Count,
                Description = detail.Desc,
                BuyPrice = detail.BuyPrice,
                IsGift = detail.IsGift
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

        invoice.InvoiceChanges = new List<InvoiceChange>()
        {
             new InvoiceChange
             {
                 ChangeText = $"ثبت فاکتور توسط {user.FullName}",
                 CreationTime = DateTime.UtcNow,
                 CreatedById = currentUserService.UserId
             }
        };
        uow.Invoices.Add(invoice);

        //TODO::
        var text = status.NotificationTemplate;
        //text = text.Replace("{{عنوان خانواده}}", familyInfo.F_Title);
        //text = text.Replace("{{مجموع فاکتور}}", factorInfo.F_SumPrice.ShowPrice(TextAfterPrice));
        //text = text.Replace("{{مجموع تخفیف}}", (factorInfo.F_SumDiscountPrice == null || factorInfo.F_SumDiscountPrice == 0 ? "---" : factorInfo.F_SumDiscountPrice.Value.ShowPrice(TextAfterPrice)));
        //text = text.Replace("{{مانده حساب}}", (factorInfo.ModPrice == 0 ? "---" : factorInfo.ModPrice.ShowPrice(TextAfterPrice)));
        //text = text.Replace("{{لینک فاکتور}}", FactorLink);
        var notification = new Notification
        {
            Text = text,
            SentAt = DateTime.UtcNow,

            IsSms = true,
            IsEmail = false
        };
        if (status.SendToFather && family.FatherId.HasValue)
        {
            var fatherNotif = notification.Clone();
            fatherNotif.PersonId = family.FatherId.Value;
            uow.Notifications.Add(fatherNotif);
        }
        if (status.SendToMother && family.MotherId.HasValue)
        {
            var motherNotif = notification.Clone();
            motherNotif.PersonId = family.MotherId.Value;
            uow.Notifications.Add(motherNotif);
        }


        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            return Result<Guid>.Failed(result.Message);

        return Result<Guid>.Ok(invoice.Id);
    }
}