using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Domain.Entities;
using Studio.Shared.Constants;
using System.Text;
using System.Text.Json;

namespace Studio.Application.Features.ShortUrl.Commands;

public class UrlClickCommandHandler(
    ICurrentTenantService currentTenantService,
    IPaymentGateway paymentGateway,
    IStudioUnitOfWork uow
    ) : IRequestHandler<UrlClickCommand, Result<UrlClickDto>>
{
    public async Task<Result<UrlClickDto>> Handle(UrlClickCommand request, CancellationToken cancellationToken)
    {
        var shortUrl = await uow.ShortUrls
            .Where(x => x.Token == request.Token)
            .SingleOrDefaultAsync(cancellationToken);

        var tenantId = currentTenantService.CurrentTenant.TenantId;

        if (shortUrl.TenantId != tenantId)
        {
            return Result<UrlClickDto>.Failed("درخوست عیجیبیست!!!");
        }

        var merchentCode = await uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.MerchentCode)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(cancellationToken);

        if (string.IsNullOrEmpty(merchentCode))
        {
            return Result<UrlClickDto>.Failed("مرچنت کد یافت نشد!!!");
        }

        if (shortUrl == null)
        {
            return Result<UrlClickDto>.Failed("لینک نامعتبر است!");
        }

        if (!shortUrl.IsActive)
        {
            return Result<UrlClickDto>.Failed("لینک غیرفعال شده است!");
        }

        if (shortUrl.ExpiresAt != null)
        {
            if (DateTime.UtcNow > shortUrl.ExpiresAt)
            {
                return Result<UrlClickDto>.Failed("لینک منقضی شده است!");
            }
        }



        shortUrl.LastClickJsonInfo = JsonSerializer.Serialize(request.ClickInfo);
        shortUrl.UsedAt = DateTime.UtcNow;

        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
        {
            return Result<UrlClickDto>.Failed(result.Message);
        }

        var json = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);

        var family = await uow.Families
            .Where(x => x.Id == json.FamilyId)
            .Select(x => new { x.Title })
            .SingleOrDefaultAsync(cancellationToken);

        if (family == null)
        {
            return Result<UrlClickDto>.Failed("اطلاعات خانواده یافت نشد!");
        }


        var person = await uow.Persons
            .Where(x => x.Id == json.PersonId)
            .Select(x => new { x.Mobile })
            .SingleOrDefaultAsync(cancellationToken);

        if (person == null)
        {
            return Result<UrlClickDto>.Failed("اطلاعات شخص پرداخت کننده یافت نشد!");
        }

        bool isPaid = await uow.OnlinePayments
            .Where(x => x.ShortUrlId == shortUrl.Id && x.VerifiedSuccess)
            .AnyAsync(cancellationToken);

        if (isPaid)
        {
            return Result<UrlClickDto>.Failed("بدهی قبلا پرداخت شده");
        }

        var tran = new OnlinePayment(
           json.FamilyId,
           shortUrl.Id,
           json.Price,
           json.IsToman,
           JsonSerializer.Serialize(request.ClickInfo),
           Domain.Enums.ClientPlatform.PortalWeb
       );

        tran.CreatedById = json.PersonId;

        if ((json.ProjectId ?? 0) > 0)
            tran.ProjectId = json.ProjectId;

        if ((json.InvoiceId ?? 0) > 0)
            tran.InvoiceId = json.InvoiceId;

        uow.OnlinePayments.Add(tran);

        result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<UrlClickDto>.Failed(result.Message);
        }

        var uri = new Uri(shortUrl.Url);
        var domain = uri.Host;

        string callbackUrl = $"https://{domain}/PayResult?t={tran.Guid}";
        StringBuilder sbDesc = new StringBuilder();
        sbDesc.Append($"پرداخت {family.Title}");

        if ((json.InvoiceId ?? 0) > 0)
        {
            var invoiceNumber = await uow.Invoices
                .Where(x => x.Id == json.InvoiceId)
                .Select(x => x.InvoiceNumber)
                .SingleAsync(cancellationToken);
            sbDesc.Append($"بابت فاکتور شماره {invoiceNumber}");
        }

        if ((json.ProjectId ?? 0) > 0)
        {
            var projectTitle = uow.Projects
                .Where(x => x.Id == json.ProjectId)
                .Select(x => x.Title)
                .SingleAsync(cancellationToken);

            sbDesc.Append($" بابت پروژه {projectTitle}");
        }

        var paymentGatewayResult = await paymentGateway.BeginAsync(new
        {
            merchant_id = merchentCode,
            amount = (json.IsToman ? (json.Price * 10) : json.Price).ToString(),
            callback_url = callbackUrl,
            description = sbDesc.ToString(),
            metadata = new
            {
                mobile = person.Mobile
            }
        });

        tran.Code = paymentGatewayResult.Data?.Code ?? 0;
        tran.Message = paymentGatewayResult.Message;
        tran.ResponseContent = paymentGatewayResult.Data?.ResponseContent;
        if (paymentGatewayResult.Success)
        {
            tran.Authority = paymentGatewayResult.Data?.Authority;
            tran.Fee = paymentGatewayResult.Data?.Fee;
        }

        result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<UrlClickDto>.Failed(result.Message);
        }

        if (!paymentGatewayResult.Success)
        {
            return Result<UrlClickDto>.Failed(paymentGatewayResult.Message);
        }

        return Result<UrlClickDto>.Ok(null);
    }
}
