using System.Text.Json;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Finance;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerBalances;

public class CustomerBalanceRefundResultDto
{
    public long RefundId { get; set; }
    public long FamilyId { get; set; }
    public long Amount { get; set; }
}

/// <summary>
/// <c>POST /CustomerBalance/Refund</c>: the page's idempotent adapter over the canonical credit refund
/// (<see cref="FinanceSession.Refund"/> — the same outgoing payment + allocation + audit as <c>/Finance/RefundCredit</c>).
/// Adds the request key (an identical retry returns the original refund) and the balance version (a refund prepared on a
/// stale balance is rejected). Every rejection below is definitive: nothing was written.
/// </summary>
public class RefundCustomerBalanceCommand : IRequest<Result<CustomerBalanceRefundResultDto>>
{
    public long FamilyId { get; set; }
    public decimal Amount { get; set; }
    public long? CashBankId { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public string Reason { get; set; }
    public string ExpectedBalanceVersion { get; set; }
    public string RequestId { get; set; }
}

public class RefundCustomerBalanceCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser)
    : IRequestHandler<RefundCustomerBalanceCommand, Result<CustomerBalanceRefundResultDto>>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static Result<CustomerBalanceRefundResultDto> Reject(string message, ErrorType type = ErrorType.Validation)
    {
        var r = Result<CustomerBalanceRefundResultDto>.Failed(type, message);
        r.NoSideEffects = true;
        return r;
    }

    public async Task<Result<CustomerBalanceRefundResultDto>> Handle(RefundCustomerBalanceCommand request, CancellationToken ct)
    {
        if (!await CustomerBalanceAccess.IsAllowedAsync(uow, currentUser, ct))
            return Reject(CustomerBalanceAccess.ForbiddenMessage, ErrorType.Forbidden);
        if (request.FamilyId <= 0)
            return Reject("مشتری مشخص نیست");
        if (request.Amount <= 0 || request.Amount != decimal.Truncate(request.Amount) || request.Amount > CustomerBalanceRules.MaxAmount)
            return Reject("مبلغ برگشتی باید عدد صحیح و بزرگ‌تر از صفر باشد");
        if (request.CashBankId is not > 0)
            return Reject("صندوق / بانک مبدأ را مشخص کنید");
        var reason = request.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 450)
            return Reject("دلیل برگشت وجه الزامی است (حداکثر ۴۵۰ نویسه)");
        if (string.IsNullOrWhiteSpace(request.ExpectedBalanceVersion) || request.ExpectedBalanceVersion.Length > 100)
            return Reject("نسخه‌ی مانده مشخص نیست؛ صفحه را تازه کنید");
        var requestId = request.RequestId?.Trim();
        if (string.IsNullOrEmpty(requestId) || requestId.Length is < 16 or > 64 || !requestId.All(char.IsAsciiLetterOrDigit))
            return Reject("شناسه‌ی درخواست نامعتبر است");

        var date = new PersianDate((request.Date ?? "").ToEnglishNumber());
        if (!date.IsValidDate)
            return Reject("تاریخ وارد شده معتبر نمی باشد");
        if (!TimeOnly.TryParse((request.Time ?? "").ToEnglishNumber(), out var time))
            return Reject("ساعت معتبر نیست");

        if (!await uow.Families.AnyAsync(x => x.Id == request.FamilyId, ct))
            return Reject("مشتری یافت نشد", ErrorType.NotFound);
        if (!await uow.Items.AnyAsync(x => x.Id == request.CashBankId, ct))
            return Reject("صندوق / بانک انتخاب‌شده معتبر نیست");

        var tenantId = tenantService.CurrentTenant.TenantId;
        var key = $"{currentUser.UserId}:{requestId}";
        var payloadHash = CustomerBalanceRules.Hash(string.Join('|', request.FamilyId, request.Amount, request.CashBankId,
            date.Date, time.ToString("HH:mm"), reason, request.ExpectedBalanceVersion));
        var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenantId, ct);

        Transaction refund = null;
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            var session = await FinanceSession.OpenAsync(uow, tenantId, request.FamilyId, tct); // takes the customer's lock

            var previous = await uow.CustomerBalanceOperations.AsNoTracking()
                .Where(x => x.Kind == CustomerBalanceOperationKinds.Refund && x.Key == key)
                .Select(x => new { x.PayloadHash, x.ResultJson }).SingleOrDefaultAsync(tct);
            if (previous != null)
            {
                if (previous.PayloadHash != payloadHash)
                    return Reject("این شناسه‌ی درخواست قبلاً با اطلاعات دیگری استفاده شده است");
                var original = JsonSerializer.Deserialize<CustomerBalanceRefundResultDto>(previous.ResultJson, Json);
                return Result<CustomerBalanceRefundResultDto>.Ok(original); // identical retry: the original refund
            }

            if (CustomerBalanceRules.BalanceVersion(session.Ledger) != request.ExpectedBalanceVersion)
                return Reject("مانده‌ی مشتری تغییر کرده است؛ صفحه را تازه کنید", ErrorType.Conflict);

            var done = session.Refund(request.Amount, date.Date, date.MiladiDate.Value.Date + time.ToTimeSpan(),
                request.CashBankId.Value, reason, isToman ? "IRT" : "IRR");
            if (!done.Success)
            {
                var failed = done.Failed<CustomerBalanceRefundResultDto>();
                failed.NoSideEffects = true;
                return failed;
            }
            refund = done.Data;

            // The result is only known after the save (refund id), so save first and record in the same transaction.
            var saved = await uow.SaveChangesAsync(tct);
            if (!saved.Success)
                return saved.Failed<CustomerBalanceRefundResultDto>();
            var data = new CustomerBalanceRefundResultDto { RefundId = refund.Id, FamilyId = request.FamilyId, Amount = (long)request.Amount };
            uow.CustomerBalanceOperations.Add(new CustomerBalanceOperation
            {
                TenantId = tenantId,
                Kind = CustomerBalanceOperationKinds.Refund,
                Key = key,
                PayloadHash = payloadHash,
                ResultJson = JsonSerializer.Serialize(data, Json)
            });
            saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result<CustomerBalanceRefundResultDto>.Ok(data) : saved.Failed<CustomerBalanceRefundResultDto>();
        }, ct);

        if (result.Success && refund != null)
            result.Message = "برگشت وجه به مشتری ثبت شد";
        return result;
    }
}
