using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Shared.Constants;
using System.Text;
using System.Text.Json;

namespace Studio.Application.Features.Transactions.Commands.CustomerCreateOnlinePayment;


public class CustomerCreateOnlinePaymentCommandHandler(
ICurrentTenantService currentTenantService,
IPaymentGatewaySelector paymentGatewaySelector,
IStudioUnitOfWork uow,
ICurrentUserService currentUserService
) : IRequestHandler<CustomerCreateOnlinePaymentCommand, Result<string>>
{
    public async Task<Result<string>> Handle(CustomerCreateOnlinePaymentCommand request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var personId = currentUserService.UserId;

        var families = await uow.Families
            .AsNoTracking()
            .Include(x => x.Transactions)
            .Where
            (x =>
                    (x.FatherId != null && x.FatherId == personId) ||
                    (x.MotherId != null && x.MotherId == personId)
            ).Select(x => new
            {
                x.Id,
                x.Title,
                DebitPrice = x.Transactions.Sum(y => y.BedPrice - y.BesPrice)
            }).ToListAsync(ct);


        var family = families.Single();

        if (family == null)
        {
            return Result<string>.Failed("اطلاعات خانواده یافت نشد!");
        }

        if (family.DebitPrice <= 0)
        {
            return Result<string>.Failed($"مبلغ بدهی شما ({family.DebitPrice}) می باشد!");
        }


        var person = await uow.Persons
            .Where(x => x.Id == personId)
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


        bool isToman = (await uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct)) == "1";

        // APP-306 (was a TODO with isPaid = false): one open session per family, and the debt re-read under the lock —
        // a payment verified meanwhile has already reduced it.
        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            await OnlinePaymentGuard.LockAsync(uow, tenantId, family.Id, ct);
            if (await OnlinePaymentGuard.HasOpenSessionAsync(uow, family.Id, ct))
            {
                return Result<string>.Conflict(OnlinePaymentGuard.InProgressMessage);
            }

            var currentDebt = await uow.Transactions
                .Where(x => x.FamilyId == family.Id)
                .SumAsync(x => x.BedPrice - x.BesPrice, ct);
            if (currentDebt <= 0)
            {
                return Result<string>.Failed("بدهی قبلا پرداخت شده");
            }

            var op = new OnlinePayment(
               family.Id,
               shortUrlId: null,
               family.DebitPrice,
               isToman,
               JsonSerializer.Serialize(request.ClickInfo),
               Domain.Enums.ClientPlatform.PortalWeb
           );

            op.CreatedById = personId;

            op.ProjectId = null;

            op.InvoiceId = null;

            uow.OnlinePayments.Add(op);

            var result = await uow.SaveChangesAsync(ct);
            if (!result.Success)
            {
                return Result<string>.Failed(result.Message);
            }

            // Tenant origin already includes scheme and port (TenantOrigin.Normalize).
            string callbackUrl = $"{currentTenantService.CurrentTenant.Domain}/PayResult?t={op.Guid}";
            var sbDesc = new StringBuilder();
            sbDesc.Append($"پرداخت {family.Title}");

            //if (json.InvoiceId.HasValue)
            //{
            //    var invoiceNumber = await uow.Invoices
            //        .Where(x => x.Id == json.InvoiceId)
            //        .Select(x => x.InvoiceNumber)
            //        .SingleAsync(ct);
            //    sbDesc.Append($"بابت فاکتور شماره {invoiceNumber}");
            //}
            //if (json.ProjectId.HasValue)
            //{
            //    var projectTitle = await uow.Projects
            //        .Where(x => x.Id == json.ProjectId)
            //        .Select(x => x.Title)
            //        .SingleAsync(ct);

            //    sbDesc.Append($" بابت پروژه {projectTitle}");
            //}
            //if ((json.InvoiceId ?? 0) == 0 && (json.ProjectId ?? 0) == 0)
            //{
            //    sbDesc.Append($"بابت بدهی");
            //}
            sbDesc.Append($"بابت بدهی");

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
