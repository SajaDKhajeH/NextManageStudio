using System.Security.Cryptography;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules;
using Studio.Application.Features.Site.Capacity;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Public;

public sealed record SiteBankAccountDto(long Id, string BankTitle, string OwnerName, string Card, string Sheba);

/// <summary>What the payment step needs. Sent only with a hold, never in the public bootstrap.</summary>
public sealed record SitePaymentOfferDto(string[] Methods, decimal DepositAmount, List<SiteBankAccountDto> Accounts);

/// <param name="PatternKey">The form path this hall and type use now (<c>child</c>, <c>family</c>, ...). The site corrects a path it saved
/// earlier from it, so the final submit asks for exactly the people the server expects.</param>
public sealed record SiteHoldDto(string HoldCode, DateTime ExpiresUtc, string Date, string Start, string End, SitePaymentOfferDto Payment, string PatternKey);

/// <summary>The studio's payment setup as the website sees it (accounts must be shown on the site and their bank item active).</summary>
internal static class SitePaymentContext
{
    public const string Unavailable = "ثبت آنلاین نوبت در حال حاضر ممکن نیست. لطفاً با آتلیه تماس بگیرید";

    public sealed record Setup(SitePaymentMode Mode, decimal DepositAmount, bool GatewayReady, List<SiteBankAccountDto> Accounts);

    public static async Task<Setup> LoadAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        var profile = await uow.SiteProfiles.AsNoTracking().Select(x => new { x.PaymentMode, x.DepositAmount }).FirstAsync(ct);
        var (gatewayReady, _) = await SitePaymentSetup.ReadAsync(uow, ct);
        var accounts = await (from account in uow.BankAccountProfiles.AsNoTracking()
                              join item in uow.Items.AsNoTracking() on account.ItemId equals item.Id
                              where account.ShownOnSite && item.Active && (account.CardNumber != null || account.Sheba != null)
                              orderby item.Priority, item.Id
                              select new SiteBankAccountDto(item.Id, item.Title, account.OwnerName, account.CardNumber, account.Sheba)).ToListAsync(ct);
        return new Setup(profile.PaymentMode, profile.DepositAmount, gatewayReady, accounts);
    }

    /// <summary>Checked again at every hold and submit: the gateway or the accounts may have changed since the mode was saved.</summary>
    public static Result Check(Setup setup)
    {
        var check = SitePaymentRules.Check(setup.Mode, setup.GatewayReady, setup.Accounts.Count);
        if (!check.Success)
            return Result.Invalid(Unavailable);
        return setup.Mode != SitePaymentMode.NoPayment && setup.DepositAmount <= 0 ? Result.Invalid(Unavailable) : Result.Ok();
    }

    public static SitePaymentOfferDto Offer(Setup setup)
    {
        var methods = new List<string>();
        if (setup.Mode == SitePaymentMode.NoPayment)
            methods.Add("none");
        if (SitePaymentRules.UsesGateway(setup.Mode))
            methods.Add("gateway");
        if (SitePaymentRules.UsesReceipt(setup.Mode))
            methods.Add("receipt");
        return new SitePaymentOfferDto([.. methods], setup.Mode == SitePaymentMode.NoPayment ? 0 : setup.DepositAmount,
            SitePaymentRules.UsesReceipt(setup.Mode) ? setup.Accounts : []);
    }
}

internal static class SiteTrackingCode
{
    /// <summary>No 0/O/1/I/L: a code read out loud or copied by hand stays unambiguous.</summary>
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public static string New() => new(RandomNumberGenerator.GetItems<char>(Alphabet, BookingRequest.CodeLength));
}

/// <summary>
/// Keeps one time for the proven mobile while the customer enters details and pays. Under the day's booking lock, in one
/// transaction: the mobile's earlier hold is dropped, the time must be a free slot of the hall, and the hold is stored with its
/// expiry. Of any number of simultaneous requests for one time exactly one wins.
/// </summary>
public record CreateSiteHoldCommand(long TopicId, long HallId, string Date, string Start) : IRequest<Result<SiteHoldDto>>;

public class CreateSiteHoldCommandHandler(
    IStudioUnitOfWork uow, ICurrentTenantService tenantService, ISiteSessionContext session, TimeProvider time)
    : IRequestHandler<CreateSiteHoldCommand, Result<SiteHoldDto>>
{
    public const string SlotTaken = "این ساعت دیگر خالی نیست. لطفاً ساعت دیگری انتخاب کنید";

    public async Task<Result<SiteHoldDto>> Handle(CreateSiteHoldCommand request, CancellationToken ct)
    {
        var mobile = session.Mobile;
        if (string.IsNullOrEmpty(mobile))
            return Result<SiteHoldDto>.Unauthorized("نشست تأیید موبایل معتبر نیست");

        var persian = new Studio.Domain.ValueObjects.PersianDate(request.Date);
        if (!persian.HasDate || !persian.IsValidDate
            || !TimeSpan.TryParseExact(request.Start, @"hh\:mm", null, out var start))
            return Result<SiteHoldDto>.Invalid("تاریخ یا ساعت نامعتبر است");
        var date = persian.MiladiDateOnly;
        var dateText = date.ToDateTime(TimeOnly.MinValue).ToShamsi(); // one spelling for the lock, the column and the panel's checks

        var offered = await SiteOffering.FindAsync(uow, request.TopicId, request.HallId, ct);
        if (!offered.Success)
            return offered.Failed<SiteHoldDto>();

        var payment = await SitePaymentContext.LoadAsync(uow, ct);
        var paymentCheck = SitePaymentContext.Check(payment);
        if (!paymentCheck.Success)
            return paymentCheck.Failed<SiteHoldDto>();

        var tenantId = tenantService.CurrentTenant.TenantId;
        var holdMinutes = await uow.SiteProfiles.AsNoTracking().Select(x => x.HoldMinutes).FirstAsync(ct);
        SiteHoldDto hold = null;
        Result conflict = null;

        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleBookingLock.For(tenantId, dateText), tct);

            var utcNow = time.GetUtcNow().UtcDateTime;
            // One live hold per mobile: choosing again moves it. Saved first so it no longer takes the new time into account.
            var mine = await uow.BookingRequests.Where(x => x.Mobile == mobile && x.Status == BookingRequestStatus.Held).ToListAsync(tct);
            foreach (var old in mine)
            {
                old.Status = BookingRequestStatus.Released;
                old.ExpiresUtc = utcNow;
            }
            if (mine.Count > 0)
            {
                var released = await uow.SaveChangesAsync(tct);
                if (!released.Success)
                    return released;
            }

            var capacity = await SiteCapacityLoader.BuildAsync(uow, [request.HallId], date, date, DateTime.Now, utcNow, tct);
            if (!capacity.IsFreeSlot(request.HallId, date, offered.Data.HallTopic.SlotMinutes, start))
            {
                conflict = Result.Conflict(SlotTaken);
                return Result.Ok();
            }

            var slot = capacity.Slots(request.HallId, date, offered.Data.HallTopic.SlotMinutes).First(s => s.Start == start);
            var row = new BookingRequest
            {
                TenantId = tenantId,
                PublicCode = SiteTrackingCode.New(),
                Mobile = mobile,
                Status = BookingRequestStatus.Held,
                HallId = request.HallId,
                PhotoTopicId = request.TopicId,
                Date = dateText,
                MiladiDate = date.ToDateTime(TimeOnly.MinValue),
                Time = slot.Start,
                EndTime = slot.End,
                CreatedUtc = utcNow,
                ExpiresUtc = utcNow.AddMinutes(holdMinutes)
            };
            uow.BookingRequests.Add(row);
            var result = await uow.SaveChangesAsync(tct);
            if (result.Success)
                hold = new SiteHoldDto(row.PublicCode, row.ExpiresUtc, dateText, row.Time.ToString(@"hh\:mm"), row.EndTime.ToString(@"hh\:mm"),
                    SitePaymentContext.Offer(payment), BookingPatternKinds.Key(offered.Data.Pattern.Kind));
            return result;
        }, ct);

        if (!saved.Success)
            return Result<SiteHoldDto>.Failed(saved.Message);
        if (conflict != null)
            return conflict.Failed<SiteHoldDto>();
        return Result<SiteHoldDto>.Ok(hold);
    }
}

/// <summary>The customer went back or left: the time is free at once.</summary>
public record ReleaseSiteHoldCommand(string HoldCode) : IRequest<Result>;

public class ReleaseSiteHoldCommandHandler(IStudioUnitOfWork uow, ISiteSessionContext session, TimeProvider time)
    : IRequestHandler<ReleaseSiteHoldCommand, Result>
{
    public async Task<Result> Handle(ReleaseSiteHoldCommand request, CancellationToken ct)
    {
        var mobile = session.Mobile;
        if (string.IsNullOrEmpty(mobile))
            return Result.Unauthorized("نشست تأیید موبایل معتبر نیست");

        var hold = await uow.BookingRequests.FirstOrDefaultAsync(
            x => x.PublicCode == request.HoldCode && x.Mobile == mobile && x.Status == BookingRequestStatus.Held, ct);
        if (hold is null)
            return Result.Ok(); // nothing to free: the same answer whether it never existed, expired or is not theirs
        hold.Status = BookingRequestStatus.Released;
        hold.ExpiresUtc = time.GetUtcNow().UtcDateTime;
        return await uow.SaveChangesAsync(ct);
    }
}
