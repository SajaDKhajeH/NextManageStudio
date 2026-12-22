using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.Schedules;
using Studio.Application.Features.Transactions;
using Studio.Application.Features.Transactions.Commands.CreateOnlinePayment;
using Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Site.Public;

/// <summary>
/// What turns a paid, cancelled or abandoned gateway booking into its final state. Every path ends here, so a payment is never
/// lost whichever of the customer's return, a later return or the expiry job sees it first.
/// </summary>
internal static class SitePaymentFinalizer
{
    /// <summary>The cause every unpaid website booking is cancelled with, so the cancellation report shows them apart.</summary>
    public const string CancelCauseTitle = "عدم پرداخت بیعانه (رزرو از وب‌سایت)";

    /// <summary>
    /// The deposit of the appointment arrived. The request becomes confirmed; if the appointment was already cancelled for lateness
    /// it is brought back when its time is still free, otherwise the request goes to staff to move (the money is never refused).
    /// Locks: the day, then the deposit — the order of the payment callback; the expiry job never takes the day lock.
    /// </summary>
    public static async Task<Result> ConfirmPaidAsync(IStudioUnitOfWork uow, int tenantId, long scheduleId, CancellationToken ct)
    {
        var date = await uow.BookingRequests.AsNoTracking().Where(x => x.ScheduleId == scheduleId).Select(x => x.Date).FirstOrDefaultAsync(ct);
        if (date is null)
            return Result.Ok();

        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleBookingLock.For(tenantId, date), tct);
            await uow.AcquireExclusiveLockAsync(ScheduleDepositLock.For(tenantId, scheduleId), tct);

            var request = await uow.BookingRequests.FirstOrDefaultAsync(x => x.ScheduleId == scheduleId, tct);
            if (request is null || request.Status is not (BookingRequestStatus.AwaitingPayment or BookingRequestStatus.Expired or BookingRequestStatus.NeedsReschedule))
                return Result.Ok();

            var schedule = await uow.Schedules.FirstAsync(x => x.Id == scheduleId, tct);
            if (!schedule.IsCanceled)
            {
                request.Status = BookingRequestStatus.Confirmed;
            }
            else
            {
                var taken = await uow.Schedules.IsSlotTakenAsync(schedule.Date, schedule.Time!.Value, schedule.EndTime!.Value, schedule.HallId, tct, excludeScheduleId: schedule.Id)
                    || await uow.IsSlotHeldAsync(schedule.Date, schedule.Time.Value, schedule.EndTime.Value, schedule.HallId, tct);
                if (taken)
                {
                    request.Status = BookingRequestStatus.NeedsReschedule;
                }
                else
                {
                    schedule.IsCanceled = false;
                    schedule.CancelCauseId = null;
                    schedule.CancelDesc = null;
                    schedule.CancelTime = null;
                    schedule.CanceledById = null;
                    request.Status = BookingRequestStatus.Confirmed;
                }
            }
            // The money arrived: staff are told once (the unique outbox row makes a repeated callback harmless).
            await SiteSmsStager.StageAsync(uow, await uow.SiteProfiles.AsNoTracking().FirstOrDefaultAsync(tct), SiteSmsEvent.GatewayPaid,
                await SiteSmsStager.ContextAsync(uow, request, tct), DateTime.UtcNow, tct);
            return await uow.SaveChangesAsync(tct);
        }, ct);
    }
}

/// <summary>Starts (or restarts) the gateway payment of an appointment waiting for it, within its deadline, on the existing deposit link.</summary>
public record StartSitePaymentCommand(string TrackingCode, Features.ShortUrl.Commands.ClickInfoDto ClickInfo) : IRequest<Result<SitePaymentStartDto>>;

public sealed record SitePaymentStartDto(string Url, DateTime ExpiresUtc);

public class StartSitePaymentCommandHandler(IStudioUnitOfWork uow, ISender sender, ISiteSessionContext session, TimeProvider time)
    : IRequestHandler<StartSitePaymentCommand, Result<SitePaymentStartDto>>
{
    public const string NotWaiting = "این درخواست در انتظار پرداخت نیست";
    public const string DeadlinePassed = "مهلت پرداخت تمام شده است. لطفاً دوباره زمان را انتخاب کنید";

    public async Task<Result<SitePaymentStartDto>> Handle(StartSitePaymentCommand request, CancellationToken ct)
    {
        var mobile = session.Mobile;
        if (string.IsNullOrEmpty(mobile))
            return Result<SitePaymentStartDto>.Unauthorized("نشست تأیید موبایل معتبر نیست");

        var code = request.TrackingCode?.Trim().ToUpperInvariant();
        var row = await uow.BookingRequests.FirstOrDefaultAsync(
            x => x.PublicCode == code && x.Mobile == mobile && x.Status == BookingRequestStatus.AwaitingPayment, ct);
        if (row?.ScheduleId is null)
            return Result<SitePaymentStartDto>.Invalid(NotWaiting);

        var scheduleId = row.ScheduleId.Value;
        if (await uow.Schedules.AnyAsync(x => x.Id == scheduleId && x.IsCanceled, ct))
            return Result<SitePaymentStartDto>.Invalid(DeadlinePassed);

        // Going to the gateway extends the deadline by a full window: the customer must be able to finish what they started.
        var holdMinutes = await uow.SiteProfiles.AsNoTracking().Select(x => x.HoldMinutes).FirstAsync(ct);
        var deadline = time.GetUtcNow().UtcDateTime.AddMinutes(holdMinutes);
        if (deadline > row.ExpiresUtc)
            row.ExpiresUtc = deadline;
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return Result<SitePaymentStartDto>.Failed(saved.Message);

        var token = await uow.ShortUrls.AsNoTracking()
            .Where(x => x.TypeEntityId == scheduleId && x.ShortUrlType == ShortUrlTypes.ScheduleDeposit && x.IsActive)
            .OrderByDescending(x => x.Id).Select(x => x.Token).FirstOrDefaultAsync(ct);
        if (token is null)
            return Result<SitePaymentStartDto>.Invalid(NotWaiting);

        // The same code path as the deposit link sent by SMS: amount from the link (made from server settings), one open session
        // per family, the gateway returns to the website origin the link carries.
        var begun = await sender.Send(new CreateOnlinePaymentCommand { Token = token, ClickInfo = request.ClickInfo }, ct);
        return begun.Success
            ? Result<SitePaymentStartDto>.Ok(new SitePaymentStartDto(begun.Data, row.ExpiresUtc))
            : begun.Failed<SitePaymentStartDto>();
    }
}

/// <summary>The customer's return from the gateway: the existing verify-and-credit (idempotent), then the request's final state.</summary>
public record CompleteSitePaymentCommand(string Transaction, string Authority, string Status) : IRequest<Result<OnlinePaymentSetResultDto>>;

public class CompleteSitePaymentCommandHandler(IStudioUnitOfWork uow, ISender sender, ICurrentTenantService tenantService)
    : IRequestHandler<CompleteSitePaymentCommand, Result<OnlinePaymentSetResultDto>>
{
    public async Task<Result<OnlinePaymentSetResultDto>> Handle(CompleteSitePaymentCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        long? scheduleId = null;
        if (Guid.TryParse(request.Transaction, out var guid))
        {
            scheduleId = await uow.OnlinePayments.AsNoTracking().Where(x => x.Guid == guid)
                .Select(x => x.ShortUrl.TypeEntityId).FirstOrDefaultAsync(ct);
            // A family removed for an abandoned payment comes back before the money is credited to it.
            if (scheduleId is > 0)
                await RestoreFamilyAsync(scheduleId.Value, ct);
        }

        var result = await sender.Send(new OnlinePaymentSetResultCommand
        { Transaction = request.Transaction, Authority = request.Authority, Status = request.Status }, ct);

        if (result.Success && result.Data.Success && scheduleId is > 0)
        {
            var finalized = await SitePaymentFinalizer.ConfirmPaidAsync(uow, tenantId, scheduleId.Value, ct);
            if (!finalized.Success)
                return Result<OnlinePaymentSetResultDto>.Failed(finalized.Message);
        }
        return result;
    }

    private async Task RestoreFamilyAsync(long scheduleId, CancellationToken ct)
    {
        var familyId = await uow.BookingRequests.AsNoTracking().Where(x => x.ScheduleId == scheduleId && x.FamilyCreated)
            .Select(x => x.FamilyId).FirstOrDefaultAsync(ct);
        if (familyId is null)
            return;
        var family = await uow.Families.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == familyId && x.Deleted, ct);
        if (family is null)
            return;
        family.Deleted = false;
        family.DeletedById = null;
        family.DeletedTime = null;
        await uow.SaveChangesAsync(ct);
    }
}

/// <summary>
/// Settles one gateway booking whose payment deadline passed (run by the expiry job for the studio of the request). First every
/// open gateway session is verified through the normal result path, so a customer who paid and never came back is credited. Then,
/// under the deposit lock the payment callback takes: paid → confirmed; unpaid → the appointment is cancelled with its own cause,
/// no SMS (nothing was staged for it), the link is switched off and a family made only for this request is removed again.
/// Returns <c>true</c> when the booking was cancelled.
/// </summary>
public record ExpireSiteBookingCommand(long RequestId) : IRequest<Result<bool>>;

public class ExpireSiteBookingCommandHandler(
    IStudioUnitOfWork uow, ISender sender, ICurrentTenantService tenantService, TimeProvider time, ILogger<ExpireSiteBookingCommandHandler> logger)
    : IRequestHandler<ExpireSiteBookingCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ExpireSiteBookingCommand command, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var utcNow = time.GetUtcNow().UtcDateTime;
        var due = await uow.BookingRequests.AsNoTracking()
            .Where(x => x.Id == command.RequestId && x.Status == BookingRequestStatus.AwaitingPayment && x.ExpiresUtc <= utcNow && x.ScheduleId != null)
            .Select(x => x.ScheduleId).FirstOrDefaultAsync(ct);
        if (due is not { } scheduleId)
            return Result<bool>.Ok(false);

        // Money the gateway holds must be found before the appointment is given up.
        var open = await uow.OnlinePayments.AsNoTracking()
            .Where(x => x.ShortUrl.TypeEntityId == scheduleId && x.ShortUrl.ShortUrlType == ShortUrlTypes.ScheduleDeposit
                && x.Authority != null && !x.VerifiedSuccess)
            .Select(x => x.Guid).ToListAsync(ct);
        foreach (var guid in open)
        {
            var settled = await sender.Send(new OnlinePaymentSetResultCommand { Transaction = guid.ToString() }, ct);
            if (!settled.Success)
            {
                logger.LogWarning("Expiry of booking request {RequestId}: verifying payment {Payment} failed: {Message}", command.RequestId, guid, settled.Message);
                // A gateway we cannot reach is not proof of "unpaid": try again on the next round.
                return Result<bool>.Failed(settled.Message);
            }
        }

        var cancelled = false;
        var paid = false;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleDepositLock.For(tenantId, scheduleId), tct);

            var request = await uow.BookingRequests.FirstOrDefaultAsync(x => x.Id == command.RequestId, tct);
            if (request is null || request.Status != BookingRequestStatus.AwaitingPayment)
                return Result.Ok();

            var credited = await uow.Transactions.Where(x => x.ScheduleId == scheduleId && x.PayRegard == PayRegards.ScheduleDeposit && !x.Deleted)
                .SumAsync(x => (decimal?)x.BesPrice, tct) ?? 0;
            if (credited > 0)
            {
                paid = true;
                return Result.Ok();
            }

            var schedule = await uow.Schedules.FirstAsync(x => x.Id == scheduleId, tct);
            if (!schedule.IsCanceled)
            {
                schedule.IsCanceled = true;
                schedule.CancelTime = DateTime.Now;
                schedule.CancelDesc = "لغو سیستمی: بیعانه در مهلت پرداخت نشد";
                schedule.CancelCauseId = await EnsureCancelCauseAsync(tenantId, tct);
                schedule.CanceledById = SeedConstants.AdminId;
            }

            var links = await uow.ShortUrls.Where(x => x.TypeEntityId == scheduleId && x.ShortUrlType == ShortUrlTypes.ScheduleDeposit && x.IsActive).ToListAsync(tct);
            foreach (var link in links)
            {
                link.IsActive = false;
                link.ExpiresAt = DateTime.Now;
            }
            request.Status = BookingRequestStatus.Expired;

            // A family made for this request alone must not stay in the customer list (a later payment brings it back).
            if (request.FamilyCreated && request.FamilyId is { } familyId
                && !await HasOtherActivityAsync(familyId, scheduleId, tct)
                && await uow.Families.FirstOrDefaultAsync(x => x.Id == familyId, tct) is { } family)
                uow.Families.Remove(family);

            cancelled = true;
            return await uow.SaveChangesAsync(tct);
        }, ct);

        if (!saved.Success)
            return Result<bool>.Failed(saved.Message);
        if (paid)
        {
            var confirmed = await SitePaymentFinalizer.ConfirmPaidAsync(uow, tenantId, scheduleId, ct);
            if (!confirmed.Success)
                return Result<bool>.Failed(confirmed.Message);
        }
        return Result<bool>.Ok(cancelled);
    }

    private async Task<bool> HasOtherActivityAsync(long familyId, long scheduleId, CancellationToken ct)
        => await uow.Schedules.AnyAsync(x => x.FamilyId == familyId && x.Id != scheduleId, ct)
           || await uow.Invoices.AnyAsync(x => x.FamilyId == familyId, ct)
           || await uow.Projects.AnyAsync(x => x.FamilyId == familyId, ct)
           || await uow.Transactions.AnyAsync(x => x.FamilyId == familyId, ct)
           || await uow.OnlinePayments.AnyAsync(x => x.FamilyId == familyId && x.VerifiedSuccess, ct);

    /// <summary>The studio's own «cancellation reason» for unpaid website bookings, made on first use (under a lock: one per studio).</summary>
    private async Task<long> EnsureCancelCauseAsync(int tenantId, CancellationToken ct)
    {
        await uow.AcquireExclusiveLockAsync($"site-cancel-cause:{tenantId}", ct);
        var existing = await uow.Items.Where(x => x.CategoryId == (short)Categories.ScheduleCancelationReason && x.Title == SitePaymentFinalizer.CancelCauseTitle)
            .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
        if (existing is { } id)
            return id;
        var item = new Item(SitePaymentFinalizer.CancelCauseTitle) { CategoryId = (short)Categories.ScheduleCancelationReason, Active = true, TenantId = tenantId };
        uow.Items.Add(item);
        await uow.SaveChangesAsync(ct);
        return item.Id;
    }
}
