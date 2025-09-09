using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;
using Studio.Shared.PG;

namespace Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult
{
    public class OnlinePaymentSetResultCommandHandler(
ICurrentTenantService currentTenantService,
IPaymentGateway paymentGateway,
IStudioUnitOfWork uow
) : IRequestHandler<OnlinePaymentSetResultCommand, Result<OnlinePaymentSetResultDto>>
    {
        public async Task<Result<OnlinePaymentSetResultDto>> Handle(OnlinePaymentSetResultCommand request, CancellationToken cancellationToken)
        {
            var tenantId = currentTenantService.CurrentTenant.TenantId;

            var merchentCode = await uow.Settings
                    .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.MerchentCode)
                    .Select(x => x.Value)
                    .SingleOrDefaultAsync(cancellationToken);

            if (string.IsNullOrEmpty(merchentCode))
            {
                return Result<OnlinePaymentSetResultDto>.Failed("مرچنت کد یافت نشد!!!");
            }

            var onlinePaymentGuid = Guid.Parse(request.Transaction);

            var onlinePayment = await uow.OnlinePayments
                .Where(x => x.Guid == onlinePaymentGuid)
                .SingleOrDefaultAsync(cancellationToken);

            if (onlinePayment == null)
            {
                return Result<OnlinePaymentSetResultDto>.Failed("تراکنش یافت نشد");
            }

            if (onlinePayment.VerifiedSuccess)
            {
                string msg = "اطلاعات پرداخت قبلاً ثبت شده و پرداخت شما موفق بوده";
                return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, msg));
            }

            if (onlinePayment.VerifyTime != null && !onlinePayment.VerifySuccess)
            {
                string msg;
                if (string.IsNullOrEmpty(onlinePayment.VerifiedMessage))
                {
                    msg = "تراکنش در حال پردازش است در صورت خطا نهایتا تا 72 ساعت آینده پول به حساب شما بازخواهد گشت";
                }
                else
                {
                    msg = onlinePayment.VerifiedMessage;
                }
                return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, msg, false));
            }
            if ((onlinePayment.Authority ?? "") != (request.Authority ?? ""))
            {
                return Result<OnlinePaymentSetResultDto>.Failed("تراکنش یافت نشد!!!");
            }


            onlinePayment.VerifyTime = DateTime.Now;
            onlinePayment.VerifySuccess = (request.Status ?? "").ToLower().Equals("ok");
            var result = await uow.SaveChangesAsync(cancellationToken);

            if (!onlinePayment.VerifySuccess)
            {
                string msg = "پرداخت انجام نشد!";
                return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, msg, false));
            }

            var paymentGatewayResult = await paymentGateway.VerifyAsync(new
            {
                amount = (long)onlinePayment.Price,
                authority = onlinePayment.Authority ?? "",
                merchant_id = merchentCode
            });
            onlinePayment.VerifiedSuccess = paymentGatewayResult.Success;
            onlinePayment.VerifiedTime = DateTime.Now;
            onlinePayment.VerifiedMessage = paymentGatewayResult.Message;
            onlinePayment.ResponseContent = paymentGatewayResult.Data?.ResponseContent;
            if (paymentGatewayResult.Success)
            {
                onlinePayment.VerifiedRefId = paymentGatewayResult.Data?.RefId;
            }
            result = await uow.SaveChangesAsync(cancellationToken);
            if (!result.Success)
            {
                return Result<OnlinePaymentSetResultDto>.Failed(result.Message);
            }
            if (!paymentGatewayResult.Success)
            {
                return Result<OnlinePaymentSetResultDto>.Failed(paymentGatewayResult.Message);
            }
            return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, "پرداخت موفقیت آمیز"));
        }
        private OnlinePaymentSetResultDto SetData(OnlinePayment onlinePayment, string message, bool success = true)
        {
            return new OnlinePaymentSetResultDto
            {
                DateTime = onlinePayment.VerifiedTime?.ToShamsiWithTime() ?? onlinePayment.VerifyTime?.ToShamsiWithTime(),
                Transaction = onlinePayment.Guid.ToString(),
                Description = onlinePayment.Description,
                Price = (onlinePayment.Price + (onlinePayment.Fee ?? 0)).ToPersianPrice(),
                RefId = (onlinePayment.VerifiedRefId?.ToPersianNumber() ?? onlinePayment.Authority?.TrimStart('A').TrimStart('0')),
                IsFromWebsite = onlinePayment.ClientPlatform == Domain.Enums.ClientPlatform.PortalWeb,
                Message = message,
                Success = success
            };
        }
    }

}
