using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Events;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Finance;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Entities;
using Studio.Domain.Events;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;

/// <summary>
/// Gateway return / verify callback (APP-301). Idempotent and race-safe:
/// <list type="number">
/// <item>Runs in one DB transaction under an application lock on the payment, so concurrent callbacks (reload, double
/// submit) are serialized; the unique index on <c>Transaction.OnlinePaymentId</c> is the database-level backstop.</item>
/// <item>A payment is credited at most once: if any ledger row (even soft-deleted) exists for it, nothing is added.</item>
/// <item>The gateway outcome is saved <b>before</b> the ledger row. If only the ledger insert fails, EF rolls back to its
/// savepoint, the verified outcome still commits, and the next callback (or the APP-300 repair script) credits it —
/// the gateway may refuse a second confirm, so losing the outcome would lose the money.</item>
/// <item>The "payment received" event (SMS) is dispatched only after commit.</item>
/// </list>
/// </summary>
public class OnlinePaymentSetResultCommandHandler(
        IDomainEventDispatcher domainEventDispatcher,
ICurrentTenantService currentTenantService,
IPaymentGatewaySelector paymentGatewaySelector,
IStudioUnitOfWork uow,
ILogger<OnlinePaymentSetResultCommandHandler> logger,
IScheduleNotifications appointmentNotifications
) : IRequestHandler<OnlinePaymentSetResultCommand, Result<OnlinePaymentSetResultDto>>
{
    private const string LedgerDelayedMessage =
        "پرداخت شما در درگاه تأیید شد اما ثبت آن در حساب شما با تأخیر انجام می‌شود. لطفاً کد پیگیری را نگه دارید.";

    public async Task<Result<OnlinePaymentSetResultDto>> Handle(OnlinePaymentSetResultCommand request, CancellationToken ct)
    {
        if (!Guid.TryParse(request.Transaction, out var onlinePaymentGuid))
            return Result<OnlinePaymentSetResultDto>.Invalid("شناسه تراکنش نامعتبر است");

        Transaction credited = null;
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(
                ScheduleNotificationLock.For(currentTenantService.CurrentTenant.TenantId), tct);
            await uow.AcquireExclusiveLockAsync($"online-payment:{onlinePaymentGuid:N}", tct);

            // Read under the lock: a concurrent callback for the same payment has either committed or not started.
            var onlinePayment = await uow.OnlinePayments
                .Include(x => x.ShortUrl)
                .Where(x => x.Guid == onlinePaymentGuid)
                .SingleOrDefaultAsync(tct);

            if (onlinePayment == null)
                return Result<OnlinePaymentSetResultDto>.NotFound("تراکنش یافت نشد");

            if (onlinePayment.VerifiedSuccess)
            {
                if (await HasLedgerEntryAsync(onlinePayment.Id, tct))
                    return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, "اطلاعات پرداخت قبلاً ثبت شده و پرداخت شما موفق بوده"));

                // Verified earlier but never credited (earlier ledger failure / APP-300): credit it now.
                credited = await CreditAsync(onlinePayment, tct);
                return Result<OnlinePaymentSetResultDto>.Ok(
                    SetData(onlinePayment, credited != null ? "پرداخت موفقیت آمیز" : LedgerDelayedMessage));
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

            onlinePayment.VerifyTime = DateTime.Now;
            onlinePayment.VerifySuccess = true; // the gateway returned to us; the real outcome is VerifiedSuccess below

            var gatewayName = await uow.Settings
                .Where(x => x.TenantId == currentTenantService.CurrentTenant.TenantId) // Setting has no tenant filter (DOM-01)
                .Where(x => x.Key == SettingKeys.PaymentGatewayName)
                .Select(x => x.Value)
                .SingleAsync(tct);

            var paymentGateway = paymentGatewaySelector.GetGateway(gatewayName);

            var paymentGatewayResult = await paymentGateway.VerifyAsync(new Common.Models.Payments.PGVerifyRequest
            {
                Amount = onlinePayment.GatewayAmountRial(), // APP-302: was Price unscaled (Toman) ≠ the Rial amount begun
                Authority = onlinePayment.Authority ?? ""
            }, tct);
            onlinePayment.VerifiedSuccess = paymentGatewayResult.Success && paymentGatewayResult.Data.FinalSuccess;
            onlinePayment.VerifiedTime = DateTime.Now;
            onlinePayment.VerifiedMessage = paymentGatewayResult.Message;
            onlinePayment.ResponseContent = paymentGatewayResult.Data?.ResponseContent;
            if (int.TryParse(paymentGatewayResult.Data?.Code, out var code))
            {
                onlinePayment.Code = code;
            }
            if (paymentGatewayResult.Success)
            {
                onlinePayment.VerifiedRefId = paymentGatewayResult.Data?.RefId;
            }

            // Persist the gateway outcome first (see class remarks).
            var saveResult = await uow.SaveChangesAsync(tct);
            if (!saveResult.Success)
            {
                return Result<OnlinePaymentSetResultDto>.Failed(
                    $"{saveResult.Message} لطفا این کد پیگیری را یادداشت کنید:{onlinePayment.Id}");
            }
            if (!paymentGatewayResult.Success)
            {
                return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, paymentGatewayResult.Message, false));
            }
            if (!paymentGatewayResult.Data.FinalSuccess)
            {
                return Result<OnlinePaymentSetResultDto>.Ok(SetData(onlinePayment, paymentGatewayResult.Data.FinalMessage, false));
            }

            // APP-306: money the gateway confirmed is always credited; a second verified payment for the same link is
            // flagged for staff (refund/settlement) instead of being dropped.
            if (onlinePayment.ShortUrlId.HasValue && await uow.OnlinePayments.AnyAsync(x =>
                    x.ShortUrlId == onlinePayment.ShortUrlId && x.Id != onlinePayment.Id && x.VerifiedSuccess, tct))
            {
                logger.LogWarning(
                    "Possible double payment: online payment {OnlinePaymentId} of family {FamilyId} was verified although short URL {ShortUrlId} already has a verified payment",
                    onlinePayment.Id, onlinePayment.FamilyId, onlinePayment.ShortUrlId);
            }

            credited = await CreditAsync(onlinePayment, tct);
            return Result<OnlinePaymentSetResultDto>.Ok(
                SetData(onlinePayment, credited != null ? "پرداخت موفقیت آمیز" : LedgerDelayedMessage));
        }, ct);

        // After commit only: the "payment received" SMS must never go out for a rolled-back credit.
        if (result.Success && credited != null)
        {
            await domainEventDispatcher.DispatchEventsAsync(credited.DomainEvents, ct);
        }
        credited?.ClearDomainEvents();

        return result;
    }

    /// <summary>Any ledger row for this payment, including soft-deleted ones (a deleted credit is never re-created).</summary>
    private Task<bool> HasLedgerEntryAsync(long onlinePaymentId, CancellationToken ct)
        => uow.Transactions
            .IgnoreQueryFilters()
            .AnyAsync(x => x.OnlinePaymentId == onlinePaymentId, ct);

    /// <summary>
    /// Adds and saves the ledger row (with its "payment received" event, dispatched by the caller after commit).
    /// Returns <c>null</c> when the save fails; the row is detached so the transaction can still commit the verify outcome.
    /// </summary>
    private async Task<Transaction> CreditAsync(OnlinePayment onlinePayment, CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        // APP-300: customer-panel payments have no ShortUrl — resolve the purpose null-safely.
        var (payRegard, scheduleId) = OnlinePaymentPurpose.Resolve(onlinePayment.ShortUrl);
        if (scheduleId is > 0)
        {
            // INFRA-06: serialized with the worker's "deposit not paid → cancel booking" step.
            await uow.AcquireExclusiveLockAsync(ScheduleDepositLock.For(tenantId, scheduleId.Value), ct);
        }
        var operationId = Guid.NewGuid();
        long[] scheduleIds = scheduleId is > 0 ? [scheduleId.Value] : [];
        var before = await appointmentNotifications.CaptureSchedulesAsync(scheduleIds, ct);
        var paidAt = onlinePayment.VerifiedTime ?? DateTime.Now;
        var pay = new Transaction
        {
            TenantId = tenantId,
            CreatedById = onlinePayment.CreatedById,
            FamilyId = onlinePayment.FamilyId,
            InvoiceId = onlinePayment.InvoiceId,
            Date = paidAt.ToShamsi(),
            MiladiDate = paidAt,
            TrackingCode = onlinePayment.VerifiedRefId,
            Description = onlinePayment.Description,
            ProjectId = onlinePayment.ProjectId,
            BedPrice = 0,
            BesPrice = onlinePayment.Price,
            PriceUnit = onlinePayment.PriceUnit,
            ScheduleId = scheduleId,
            OnlinePaymentId = onlinePayment.Id,
            PayRegard = payRegard
        };
        uow.Transactions.Add(pay);

        // Finance V3: split the confirmed amount with the «بابت» stored on the link (or the server default). Never
        // refused — the gateway already holds the money; an unresolved excess becomes free credit.
        // A busy customer lock must not roll back the gateway verification: the payment is then credited unallocated
        // (project prepayment / free credit, usable later with Finance/ApplyCredit).
        try
        {
            var session = await FinanceSession.OpenAsync(uow, tenantId, onlinePayment.FamilyId, ct, actorId: onlinePayment.CreatedById);
            session.AllocateReceipt(pay, ReadAllocation(onlinePayment.ShortUrl), strict: false);
        }
        catch (TimeoutException)
        {
            logger.LogWarning("Online payment {OnlinePaymentId}: finance lock busy, credited without allocation", onlinePayment.Id);
        }

        var family = await uow.Families
            .Where(x => x.Id == onlinePayment.FamilyId)
            .Select(x => new
            {
                x.FatherId,
                x.MotherId,
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleAsync(ct);

        var photoTopicTitle = "";
        if ((pay.ScheduleId ?? 0) > 0)
        {
            photoTopicTitle = await uow.Schedules
                .Where(x => x.Id == pay.ScheduleId)
                .Select(x => x.PhotoTopic.Title)
                .SingleOrDefaultAsync(ct) ?? "";
        }

        pay.AddDomainEvent(new CreateTransactionEvent
        {
            PhotoTopicTitle = photoTopicTitle,
            Date = pay.Date,
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            Price = onlinePayment.Price.ToFinanPrice(),
            Time = pay.MiladiDate.TimeOfDay.ToTime(),
            PayRegard = pay.PayRegard,
            InvoiceId = pay.InvoiceId,
            ProjectId = pay.ProjectId,
            ScheduleId = pay.ScheduleId,
            Receiver = currentTenantService.CurrentTenant.TenantName
        });

        // Stage from the pending credit so ledger and queue share EF's savepoint. A failed ledger save must still
        // leave the earlier gateway verification committed and retryable, without leaking staged notification work.
        var after = scheduleId is > 0
            ? ScheduleNotificationOperations.ApplyDepositDelta(before, scheduleId.Value, pay.BesPrice)
            : before;
        await appointmentNotifications.StageAsync(before, after, operationId, ct);
        var saveResult = await uow.SaveChangesAsync(ct);
        if (saveResult.Success)
            return pay;
        appointmentNotifications.DiscardOperation(operationId);

        // EF rolled the failed insert back to its savepoint; drop it from the tracker so the commit only carries
        // the verify outcome. The next callback / APP-300 repair script credits the payment.
        pay.ClearDomainEvents();
        uow.Transactions.Entry(pay).State = EntityState.Detached;
        foreach (var allocation in uow.PaymentAllocations.Local.Where(a => ReferenceEquals(a.Payment, pay)).ToList())
            uow.PaymentAllocations.Entry(allocation).State = EntityState.Detached;
        return null;
    }

    /// <summary>The allocation saved with a payment link (<c>Notification/Create</c>); null for panel payments / old links.</summary>
    private static PaymentAllocationRequest ReadAllocation(Domain.Entities.ShortUrl shortUrl)
    {
        if (string.IsNullOrWhiteSpace(shortUrl?.JsonData))
            return null;
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<Dtos.ShortUrl.ShortUrlPaymentInfo>(shortUrl.JsonData)?.Allocation;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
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