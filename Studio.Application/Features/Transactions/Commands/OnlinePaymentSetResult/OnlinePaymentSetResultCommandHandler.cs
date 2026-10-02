using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Events;
using Studio.Domain.Entities;
using Studio.Domain.Events;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;

public class OnlinePaymentSetResultCommandHandler(
        IDomainEventDispatcher domainEventDispatcher,
ICurrentTenantService currentTenantService,
IPaymentGatewaySelector paymentGatewaySelector,
IStudioUnitOfWork uow
) : IRequestHandler<OnlinePaymentSetResultCommand, Result<OnlinePaymentSetResultDto>>
{
    public async Task<Result<OnlinePaymentSetResultDto>> Handle(OnlinePaymentSetResultCommand request, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var onlinePaymentGuid = Guid.Parse(request.Transaction);

        var onlinePayment = await uow.OnlinePayments
            .Include(x => x.ShortUrl)
            .Where(x => x.Guid == onlinePaymentGuid)
            .SingleOrDefaultAsync(ct);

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
        //if ((onlinePayment.Authority ?? "") != (request.Authority ?? ""))
        //{
        //    return Result<OnlinePaymentSetResultDto>.Failed("تراکنش یافت نشد!!!");
        //}


        onlinePayment.VerifyTime = DateTime.Now;
        onlinePayment.VerifySuccess = true;//(request.Status ?? "").ToLower().Equals("ok");
        var result = await uow.SaveChangesAsync(ct);

        if (!onlinePayment.VerifySuccess)
        {
            string msg = "پرداخت انجام نشد!";
            return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, msg, false));
        }

        var gatewayName = await uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.PaymentGatewayName)
            .Select(x => x.Value)
            .SingleAsync(ct);

        var paymentGateway = paymentGatewaySelector.GetGateway(gatewayName);

        var paymentGatewayResult = await paymentGateway.VerifyAsync(new Common.Models.Payments.PGVerifyRequest
        {
            Amount = (long)onlinePayment.Price,
            Authority = onlinePayment.Authority ?? ""
        }, ct);
        onlinePayment.VerifiedSuccess = paymentGatewayResult.Success && paymentGatewayResult.Data.FinalSuccess;
        onlinePayment.VerifiedTime = DateTime.Now;
        onlinePayment.VerifiedMessage = paymentGatewayResult.Message;
        onlinePayment.ResponseContent = paymentGatewayResult.Data?.ResponseContent;
        try
        {
            onlinePayment.Code = int.Parse(paymentGatewayResult.Data?.Code ?? "1002");
        }
        catch { }
        if (paymentGatewayResult.Success)
        {
            onlinePayment.VerifiedRefId = paymentGatewayResult.Data?.RefId;
        }
        result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, result.Message, false));
        }
        if (!paymentGatewayResult.Success)
        {
            return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, paymentGatewayResult.Message, false));
        }

        if (!paymentGatewayResult.Data.FinalSuccess)
        {
            return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, paymentGatewayResult.Data.FinalMessage, false));
        }

        var pay = new Transaction
        {
            TenantId = tenantId,
            CreatedById = onlinePayment.CreatedById,
            FamilyId = onlinePayment.FamilyId,
            InvoiceId = onlinePayment.InvoiceId,
            Date = onlinePayment.VerifiedTime.Value.ToShamsi(),
            MiladiDate = onlinePayment.VerifiedTime.Value,
            //PayTypeId = request.PayTypeId,
            TrackingCode = onlinePayment.VerifiedRefId,
            Description = onlinePayment.Description,
            //CashBankId = request.CashBankId,
            ProjectId = onlinePayment.ProjectId,
            BedPrice = 0,
            BesPrice = onlinePayment.Price,
            PriceUnit = onlinePayment.PriceUnit,
            ScheduleId = onlinePayment.ShortUrl.ShortUrlType == Domain.Enums.ShortUrlTypes.ScheduleDeposit ?
                         onlinePayment.ShortUrl.TypeEntityId : null,
            OnlinePaymentId = onlinePayment.Id,
            PayRegard = onlinePayment.ShortUrl.ShortUrlType == Domain.Enums.ShortUrlTypes.ScheduleDeposit ?
                        Domain.Enums.PayRegards.ScheduleDeposit : Domain.Enums.PayRegards.CustomerPay
        };
        uow.Transactions.Add(pay);

        var family = await uow.Families
            .Where(x => x.Id == onlinePayment.FamilyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile,
                DebitPrice = x.Transactions.Sum(y => y.BedPrice - y.BesPrice)
            }).SingleAsync(ct);

        var photoTopicTitle = "";
        if ((pay.ScheduleId ?? 0) > 0)
        {
            photoTopicTitle = await uow.Schedules
            .Where(x => x.Id == pay.ScheduleId)
            .Include(x => x.PhotoTopic)
            .Select(x => x.PhotoTopic.Title)
            .SingleAsync(ct);
        }

        var payEvent = new CreateTransactionEvent
        {
            PhotoTopicTitle = photoTopicTitle,
            Date = pay.Date,
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            Price = onlinePayment.Price.ToFinanPrice(),
            //family.DebitPrice.ToFinanPrice(),
            Time = pay.MiladiDate.TimeOfDay.ToTime(),
            PayRegard = pay.PayRegard,
            InvoiceId = pay.InvoiceId,
            ProjectId = pay.ProjectId,
            ScheduleId = pay.ScheduleId
        };
        payEvent.Receiver = currentTenantService.CurrentTenant.TenantName;
        pay.AddDomainEvent(payEvent);

        result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
        {
            pay.ClearDomainEvents();
            return Result<OnlinePaymentSetResultDto>.Failed($"{result.Message} لطفا این کد پیگیری را یادداشت کنید:{onlinePayment.Id}");
        }

        await domainEventDispatcher.DispatchEventsAsync(pay.DomainEvents, ct);
        pay.ClearDomainEvents();


        return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, "پرداخت موفقیت آمیز"));
    }
    private OnlinePaymentSetResultDto SetData(OnlinePayment onlinePayment, string message, bool success = true)
    {
        var refId = onlinePayment.VerifiedRefId;
        if (string.IsNullOrEmpty(refId) || refId == "0")
        {
            refId = onlinePayment.Authority;
        }
        if (string.IsNullOrEmpty(refId))
        {
            refId = "op-" + onlinePayment.Id.ToString();
        }
        if (long.TryParse(refId, out _))
        {
            refId = refId.ToPersianNumber();
        }
        var dateTime =
            onlinePayment.VerifiedTime?.ToShamsiWithTime() ??
            onlinePayment.VerifyTime?.ToShamsiWithTime();

        if (!string.IsNullOrEmpty(dateTime))
        {
            dateTime = dateTime.ToPersianNumber();
        }

        return new OnlinePaymentSetResultDto
        {
            DateTime = dateTime,
            Transaction = onlinePayment.Guid.ToString(),
            Description = onlinePayment.Description,
            Price = (onlinePayment.Price + (onlinePayment.Fee ?? 0)).ToPersianPrice(),
            //RefId = (onlinePayment.VerifiedRefId?.ToPersianNumber() ?? onlinePayment.Authority?.TrimStart('A').TrimStart('0')),
            RefId = refId,
            IsFromWebsite = onlinePayment.ClientPlatform == Domain.Enums.ClientPlatform.PortalWeb,
            Message = message,
            Success = success
        };
    }
}