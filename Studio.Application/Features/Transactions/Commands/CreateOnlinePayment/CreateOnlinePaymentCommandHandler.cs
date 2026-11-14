using Studio.Shared.Tenancy;
using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos.ShortUrl;
using Studio.Domain.Entities;
using Studio.Shared.Constants;
using System.Text;
using System.Text.Json;

namespace Studio.Application.Features.Transactions.Commands.CreateOnlinePayment;

public class CreateOnlinePaymentCommandHandler(
ICurrentTenantService currentTenantService,
IPaymentGatewaySelector paymentGatewaySelector,
IStudioUnitOfWork uow
) : IRequestHandler<CreateOnlinePaymentCommand, Result<string>>
{
    public async Task<Result<string>> Handle(CreateOnlinePaymentCommand request, CancellationToken ct)
    {
        var shortUrl = await uow.ShortUrls
            .Where(x => x.Token == request.Token)
            .SingleOrDefaultAsync(ct);


        if (shortUrl == null)
        {
            return Result<string>.Failed("لینک نامعتبر است!");
        }

        if (!shortUrl.IsActive)
        {
            return Result<string>.Failed("لینک غیرفعال شده است!");
        }

        if (shortUrl.ExpiresAt != null)
        {
            if (DateTime.Now > shortUrl.ExpiresAt)
            {
                return Result<string>.Failed("لینک منقضی شده است!");
            }
        }

        var tenantId = currentTenantService.CurrentTenant.TenantId;

        if (shortUrl.TenantId != tenantId)
        {
            return Result<string>.Failed("درخوست عیجیبیست!!!");
        }

        var json = JsonSerializer.Deserialize<ShortUrlPaymentInfo>(shortUrl.JsonData);

        var family = await uow.Families
            .Where(x => x.Id == json.FamilyId)
            .Select(x => new { x.Title })
            .SingleOrDefaultAsync(ct);

        if (family == null)
        {
            return Result<string>.Failed("اطلاعات خانواده یافت نشد!");
        }


        var person = await uow.Persons
            .Where(x => x.Id == json.PersonId)
            .Select(x => new { x.Mobile })
            .SingleOrDefaultAsync(ct);

        if (person == null)
        {
            return Result<string>.Failed("اطلاعات شخص پرداخت کننده یافت نشد!");
        }


        var paymentGatewayName = await uow.Settings
                .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.PaymentGatewayName)
                .Select(x => x.Value)
                .SingleOrDefaultAsync(ct);

        if (string.IsNullOrEmpty(paymentGatewayName))
        {
            return Result<string>.Failed("اطلاعات درگاه پرداخت برای شما موجود نیست!");
        }

        // APP-306: check + begin under a per-family lock in one transaction (the gateway call included, so a parallel
        // request sees this session's authority). A failure rolls the attempt back.
        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            await OnlinePaymentGuard.LockAsync(uow, tenantId, json.FamilyId, ct);
            if (await OnlinePaymentGuard.HasOpenSessionAsync(uow, json.FamilyId, ct))
            {
                return Result<string>.Conflict(OnlinePaymentGuard.InProgressMessage);
            }

            bool isPaid = await uow.OnlinePayments
                .Where(x => x.ShortUrlId == shortUrl.Id && x.VerifiedSuccess)
                .AnyAsync(ct);

            if (isPaid)
            {
                return Result<string>.Failed("بدهی قبلا پرداخت شده");
            }

            var op = new OnlinePayment(
               json.FamilyId,
               shortUrl.Id,
               json.Price,
               json.IsToman,
               JsonSerializer.Serialize(request.ClickInfo),
               Domain.Enums.ClientPlatform.PortalWeb
           );

            op.CreatedById = json.PersonId;

            op.ProjectId = json.ProjectId;

            op.InvoiceId = json.InvoiceId;

            uow.OnlinePayments.Add(op);

            var result = await uow.SaveChangesAsync(ct);
            if (!result.Success)
            {
                return Result<string>.Failed(result.Message);
            }

            // Gateway returns the customer to the same origin (scheme + host + port) the payment link was issued on.
            string callbackUrl = $"{TenantOrigin.OfUrl(shortUrl.Url)}/PayResult?t={op.Guid}";
            StringBuilder sbDesc = new StringBuilder();
            sbDesc.Append($"پرداخت {family.Title}");

            if (json.InvoiceId.HasValue)
            {
                var invoiceNumber = await uow.Invoices
                    .Where(x => x.Id == json.InvoiceId)
                    .Select(x => x.InvoiceNumber)
                    .SingleAsync(ct);
                sbDesc.Append($"بابت فاکتور شماره {invoiceNumber}");
            }
            if (json.ProjectId.HasValue)
            {
                var projectTitle = await uow.Projects
                    .Where(x => x.Id == json.ProjectId)
                    .Select(x => x.Title)
                    .SingleAsync(ct);

                sbDesc.Append($" بابت پروژه {projectTitle}");
            }
            if ((json.InvoiceId ?? 0) == 0 && (json.ProjectId ?? 0) == 0)
            {
                sbDesc.Append($"بابت بدهی");
            }

            var gatewayName = await uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.PaymentGatewayName)
            .Select(x => x.Value)
            .SingleAsync(ct);


            var paymentGateway = paymentGatewaySelector.GetGateway(gatewayName);

            var paymentGatewayResult = await paymentGateway.BeginAsync(new Common.Models.Payments.PGBeginRequest
            {
                Amount = op.GatewayAmountRial(), // APP-302: one conversion for begin and verify
                CallbackUrl = callbackUrl,
                Description = sbDesc.ToString(),
                PayerMobile = person.Mobile,
                OrderId = op.Id.ToString()
            }, ct);

            op.Code = paymentGatewayResult.Data?.Code ?? 0;
            op.Message = paymentGatewayResult.Message;
            op.ResponseContent = paymentGatewayResult.Data?.ResponseContent;
            if (paymentGatewayResult.Success)
            {
                op.Authority = paymentGatewayResult.Data?.Authority;
                op.Fee = paymentGatewayResult.Data?.Fee;
            }

            result = await uow.SaveChangesAsync(ct);
            if (!result.Success)
            {
                return Result<string>.Failed(result.Message);
            }

            if (!paymentGatewayResult.Success)
            {
                return Result<string>.Failed(paymentGatewayResult.Message);
            }
            return Result<string>.Ok(paymentGatewayResult.Data.Url);
        }, ct);
    }
}