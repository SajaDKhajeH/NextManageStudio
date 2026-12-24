using System.Security.Cryptography;
using System.Text.Json;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.Families;
using Studio.Application.Features.Schedules;
using Studio.Application.Features.Site.Capacity;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Site.Public;

public sealed record SiteSubmitResultDto(string TrackingCode, string Status, string Date, string Start, string End);

/// <summary>The words the customer sees for a request. The same on submit and on the status page.</summary>
public static class SiteRequestStates
{
    public const string Held = "held";
    public const string Pending = "pending";
    public const string Confirmed = "confirmed";
    public const string Cancelled = "cancelled";
    public const string Expired = "expired";
    /// <summary>The appointment is made and the customer is to pay at the gateway.</summary>
    public const string Payment = "payment";
    /// <summary>Paid, but the time is no longer free: staff will move it.</summary>
    public const string Reschedule = "reschedule";
}

/// <summary>
/// Final step of a booking with a receipt or without payment. In one transaction, under the same locks and in the same order
/// as the other public booking (the day, then the mobile): the hold is checked again, the family is found by mobile (an
/// existing family is never changed, a new one is made from the form), the appointment is created as the payment method
/// requires, and the receipt and tracking code are stored. Pressing the button twice, or sending again with another request
/// id for a hold already submitted, returns the same request.
/// Notifications are deliberately not staged here: the website's SMS is phase 5, and the reminders and the auto-cancel of the
/// unpaid-deposit flow must not start for requests waiting on a receipt.
/// </summary>
public record SubmitSiteRequestCommand(string DataJson, byte[] Receipt) : IRequest<Result<SiteSubmitResultDto>>;

public class SubmitSiteRequestCommandHandler(
    IStudioUnitOfWork uow, ICurrentTenantService tenantService, ISiteSessionContext session, TimeProvider time)
    : IRequestHandler<SubmitSiteRequestCommand, Result<SiteSubmitResultDto>>
{
    public const int MaxJsonLength = 8_000;
    public const int MaxUnpaidFutureBookings = 2;
    public const string BadRequest = "اطلاعات ارسالی معتبر نیست";
    public const string HoldMissing = "رزرو موقت شما پیدا نشد. لطفاً دوباره زمان را انتخاب کنید";
    public const string MethodNotOffered = "این روش پرداخت فعال نیست";
    public const string TooManyUnpaid = "برای هر شماره حداکثر دو نوبت آینده بدون پرداخت ثبت می‌شود";
    public const string FamilyBusy = "برای شما در این ساعت نوبت دیگری ثبت شده است";
    public const string DiscoveryInvalid = "نحوه آشنایی معتبر نیست";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<Result<SiteSubmitResultDto>> Handle(SubmitSiteRequestCommand command, CancellationToken ct)
    {
        var mobile = session.Mobile;
        if (string.IsNullOrEmpty(mobile))
            return Result<SiteSubmitResultDto>.Unauthorized("نشست تأیید موبایل معتبر نیست");

        var data = Parse(command.DataJson);
        if (data is null || data.ClientRequestId == Guid.Empty || string.IsNullOrWhiteSpace(data.HoldCode))
            return Result<SiteSubmitResultDto>.Invalid(BadRequest);
        if (!await SiteGate.IsOpenAsync(uow, ct))
            return Result<SiteSubmitResultDto>.NotFound(SiteGate.Closed);

        var hold = await uow.BookingRequests.AsNoTracking()
            .Where(x => x.PublicCode == data.HoldCode && x.Mobile == mobile)
            .Select(x => new { x.Id, x.Date, x.HallId, x.PhotoTopicId })
            .FirstOrDefaultAsync(ct);
        if (hold is null)
            return Result<SiteSubmitResultDto>.Invalid(HoldMissing);

        // Everything that needs no lock is refused first.
        var method = data.PaymentMethod?.Trim().ToLowerInvariant() switch
        {
            "none" => BookingPaymentMethod.None,
            "receipt" => BookingPaymentMethod.Receipt,
            "gateway" => (BookingPaymentMethod?)BookingPaymentMethod.Gateway,
            _ => null
        };
        if (method is null)
            return Result<SiteSubmitResultDto>.Invalid(BadRequest);

        var offered = await SiteOffering.FindAsync(uow, hold.PhotoTopicId, hold.HallId, ct);
        if (!offered.Success)
            return offered.Failed<SiteSubmitResultDto>();

        var payment = await SitePaymentContext.LoadAsync(uow, ct);
        var paymentCheck = SitePaymentContext.Check(payment);
        if (!paymentCheck.Success)
            return paymentCheck.Failed<SiteSubmitResultDto>();
        var allowed = method switch
        {
            BookingPaymentMethod.None => payment.Mode == SitePaymentMode.NoPayment,
            BookingPaymentMethod.Receipt => SitePaymentRules.UsesReceipt(payment.Mode),
            _ => SitePaymentRules.UsesGateway(payment.Mode)
        };
        if (!allowed)
            return Result<SiteSubmitResultDto>.Invalid(MethodNotOffered);

        string receiptType = null;
        if (method == BookingPaymentMethod.Receipt)
        {
            if (command.Receipt is not { Length: > 0 })
                return Result<SiteSubmitResultDto>.Invalid(SiteReceiptRules.Required);
            var receiptCheck = SiteReceiptRules.Check(command.Receipt);
            if (!receiptCheck.Success)
                return receiptCheck.Failed<SiteSubmitResultDto>();
            receiptType = receiptCheck.Data;
        }
        else if (command.Receipt is { Length: > 0 })
            return Result<SiteSubmitResultDto>.Invalid(SiteReceiptRules.NotAllowed);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var people = SiteSubmissionRules.Check(offered.Data.Pattern.Kind, data.Child, data.Parent, mobile, today);
        if (!people.Success)
            return people.Failed<SiteSubmitResultDto>();

        // The chosen sample must be a live sample of the held type, in this studio (the tenant filter).
        long? sampleMediaId = null;
        if (data.SampleId is { } sampleId)
        {
            sampleMediaId = await uow.SiteMedias.AsNoTracking()
                .Where(x => x.PublicId == sampleId && x.Purpose == SiteMediaPurpose.Sample && x.Topic.ItemId == hold.PhotoTopicId)
                .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
            if (sampleMediaId is null)
                return Result<SiteSubmitResultDto>.Invalid(SiteSampleChoice.Unavailable);
        }

        if (data.DiscoveryMethodId is { } discoveryId && !await uow.Items.AsNoTracking()
                .AnyAsync(x => x.Id == discoveryId && x.CategoryId == (short)Categories.DiscoveryMethod && x.Active, ct))
            return Result<SiteSubmitResultDto>.Invalid(DiscoveryInvalid);

        var tenantId = tenantService.CurrentTenant.TenantId;
        var site = await uow.SiteProfiles.AsNoTracking().Select(x => new { x.WebsiteBookingMethodId, x.HoldMinutes }).FirstAsync(ct);
        var websiteMethodId = site.WebsiteBookingMethodId;
        SiteSubmitResultDto outcome = null;
        Result refusal = null;

        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            // Same order as the legacy public booking (day, then mobile), so the two can never wait on each other.
            await uow.AcquireExclusiveLockAsync(ScheduleBookingLock.For(tenantId, hold.Date), tct);
            await FamilyMobileGuard.LockAsync(uow, tenantService, tct, mobile);

            var again = await uow.BookingRequests.AsNoTracking().FirstOrDefaultAsync(x => x.ClientRequestId == data.ClientRequestId, tct);
            if (again is not null)
            {
                if (again.Mobile == mobile)
                    outcome = Describe(again);
                else
                    refusal = Result.Invalid(BadRequest);
                return Result.Ok();
            }

            var request = await uow.BookingRequests.FirstOrDefaultAsync(x => x.Id == hold.Id && x.Mobile == mobile, tct);
            if (request is null || request.Status == BookingRequestStatus.Released)
            {
                refusal = Result.Invalid(HoldMissing);
                return Result.Ok();
            }
            if (request.Status is BookingRequestStatus.PendingReview or BookingRequestStatus.Confirmed)
            {
                outcome = Describe(request); // already submitted (another request id): the same request, not a second booking
                return Result.Ok();
            }

            // A live hold is the customer's own: only the other bookings count, and the lead time no longer applies. An expired
            // one is taken again only if the time is still free (and still offered).
            var utcNow = time.GetUtcNow().UtcDateTime;
            var live = request.Status == BookingRequestStatus.Held && request.ExpiresUtc > utcNow;
            var date = DateOnly.FromDateTime(request.MiladiDate);
            var capacity = await SiteCapacityLoader.BuildAsync(uow, [request.HallId], date, date, DateTime.Now, utcNow, tct, request.Id);
            if (!capacity.IsFreeSlot(request.HallId, date, offered.Data.HallTopic.SlotMinutes, request.Time, applyLeadTime: !live))
            {
                refusal = Result.Conflict(CreateSiteHoldCommandHandler.SlotTaken);
                return Result.Ok();
            }

            if (method == BookingPaymentMethod.None)
            {
                var unpaid = await uow.BookingRequests
                    .Where(r => r.Mobile == mobile && r.PaymentMethod == BookingPaymentMethod.None
                        && r.Status == BookingRequestStatus.Confirmed && r.MiladiDate >= today.ToDateTime(TimeOnly.MinValue))
                    .Join(uow.Schedules, r => r.ScheduleId, s => s.Id, (r, s) => s.IsCanceled)
                    .CountAsync(canceled => !canceled, tct);
                if (unpaid >= MaxUnpaidFutureBookings)
                {
                    refusal = Result.Invalid(TooManyUnpaid);
                    return Result.Ok();
                }
            }

            var p = people.Data;
            var familyId = await FindFamilyAsync(mobile, tct);
            Family newFamily = null;
            if (familyId is { } existingId)
            {
                if (await uow.Schedules.FamilyHasOverlapAsync(request.Date, request.Time, request.EndTime, existingId, tct))
                {
                    refusal = Result.Conflict(FamilyBusy);
                    return Result.Ok();
                }
            }
            else
            {
                newFamily = NewFamily(p, data.DiscoveryMethodId);
                uow.Families.Add(newFamily);
            }

            var schedule = new Schedule
            {
                Date = request.Date,
                MiladiDate = request.MiladiDate,
                Time = request.Time,
                Duration = (int)(request.EndTime - request.Time).TotalMinutes,
                HallId = request.HallId,
                LocationId = offered.Data.LocationId,
                PhotoTopicId = request.PhotoTopicId,
                // Set straight from the site's own setting: staff may switch the booking-method item off, which must not block this.
                BookingMethodId = websiteMethodId,
                // A payment is expected only when the studio asked for one; no website booking is held back by "deposit required".
                RequiredGetDeposit = method != BookingPaymentMethod.None,
                Description = SiteSampleChoice.ScheduleDescription(request.PublicCode, sampleMediaId is not null),
                CreatedById = SeedConstants.AdminId
            };
            if (newFamily is not null)
                schedule.Family = newFamily;
            else
                schedule.FamilyId = familyId!.Value;
            uow.Schedules.Add(schedule);
            var first = await uow.SaveChangesAsync(tct);
            if (!first.Success)
                return first;

            request.Status = method switch
            {
                BookingPaymentMethod.None => BookingRequestStatus.Confirmed,
                BookingPaymentMethod.Receipt => BookingRequestStatus.PendingReview,
                _ => BookingRequestStatus.AwaitingPayment
            };
            request.FamilyCreated = newFamily is not null;
            if (method == BookingPaymentMethod.Gateway)
            {
                // The deadline is now the payment deadline; starting a payment extends it. The link carries the studio's website
                // origin, so the gateway returns the customer to the website and not to the panel.
                request.ExpiresUtc = utcNow.AddMinutes(site.HoldMinutes);
                var personId = newFamily is not null ? (newFamily.FatherId ?? newFamily.MotherId) : await FindPersonAsync(mobile, tct);
                var info = new Dtos.ShortUrl.ShortUrlPaymentInfo
                {
                    ScheduleId = schedule.Id,
                    FamilyId = schedule.FamilyId,
                    PersonId = personId ?? 0,
                    Price = payment.DepositAmount,
                    IsToman = await Features.CustomerBalances.CustomerBalanceReader.IsTomanAsync(uow, tenantId, tct),
                    ShortUrlPaymentType = ShortUrlPaymentTypes.ScheduleDeposit
                };
                var origin = Shared.Tenancy.TenantOrigin.Normalize(
                    await uow.Tenants.AsNoTracking().Where(x => x.Id == tenantId).Select(x => x.BookingUrl).FirstAsync(tct), "https");
                var token = Guid.NewGuid().ToString();
                uow.ShortUrls.Add(new Domain.Entities.ShortUrl(token, $"{origin}/pay/{token}", JsonSerializer.Serialize(info),
                    DateTime.Now.AddDays(1), tenantId, ShortUrlTypes.ScheduleDeposit, schedule.Id));
            }
            request.ClientRequestId = data.ClientRequestId;
            request.PaymentMethod = method;
            request.SubmittedUtc = utcNow;
            request.DepositAmount = method == BookingPaymentMethod.None ? 0 : payment.DepositAmount;
            request.DiscoveryMethodId = data.DiscoveryMethodId;
            request.SampleMediaId = sampleMediaId;
            request.PeopleJson = JsonSerializer.Serialize(new { child = p.Child, parent = p.Parent }, Json);
            request.FamilyId = schedule.FamilyId;
            request.ScheduleId = schedule.Id;
            if (receiptType is not null)
                uow.BookingReceipts.Add(new BookingReceipt
                {
                    TenantId = tenantId,
                    BookingRequestId = request.Id,
                    ContentType = receiptType,
                    Size = command.Receipt.Length,
                    Sha256 = SHA256.HashData(command.Receipt),
                    Content = command.Receipt,
                    CreatedUtc = utcNow
                });
            // The website's own SMS are written with the booking and sent later; a failing gateway can never fail the booking.
            // Gateway bookings tell staff once the money has arrived (SitePaymentFinalizer), not now.
            var smsEvent = method switch
            {
                BookingPaymentMethod.None => (SiteSmsEvent?)SiteSmsEvent.SubmittedNoPayment,
                BookingPaymentMethod.Receipt => SiteSmsEvent.SubmittedWithReceipt,
                _ => null
            };
            if (smsEvent is { } smsKind)
            {
                var topicTitle = await uow.Items.AsNoTracking().Where(x => x.Id == request.PhotoTopicId).Select(x => x.Title).FirstOrDefaultAsync(tct);
                await SiteSmsStager.StageAsync(uow, await uow.SiteProfiles.AsNoTracking().FirstAsync(tct), smsKind,
                    new SiteSmsContext(request, p.Parent.FirstName, tenantService.CurrentTenant.TenantName, topicTitle), utcNow, tct);
            }
            var second = await uow.SaveChangesAsync(tct);
            if (second.Success)
                outcome = Describe(request);
            return second;
        }, ct);

        if (!saved.Success)
            return Result<SiteSubmitResultDto>.Failed(saved.Message);
        if (refusal != null)
            return refusal.Failed<SiteSubmitResultDto>();
        return Result<SiteSubmitResultDto>.Ok(outcome);
    }

    private static SiteSubmitResultDto Describe(BookingRequest r) => new(
        r.PublicCode,
        r.Status switch
        {
            BookingRequestStatus.Confirmed => SiteRequestStates.Confirmed,
            BookingRequestStatus.AwaitingPayment => SiteRequestStates.Payment,
            BookingRequestStatus.NeedsReschedule => SiteRequestStates.Reschedule,
            _ => SiteRequestStates.Pending
        },
        r.Date, r.Time.ToString(@"hh\:mm"), r.EndTime.ToString(@"hh\:mm"));

    /// <summary>The same resolution as customer login (father of the oldest family first, then mother), so one mobile is one customer.</summary>
    private async Task<long?> FindFamilyAsync(string mobile, CancellationToken ct)
        => await uow.Families.Where(x => x.FatherId != null && x.Father.Mobile == mobile).OrderBy(x => x.Id)
               .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct)
           ?? await uow.Families.Where(x => x.MotherId != null && x.Mother.Mobile == mobile).OrderBy(x => x.Id)
               .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);

    /// <summary>The person of the existing family that owns the mobile (the payer of the deposit link).</summary>
    private async Task<long?> FindPersonAsync(string mobile, CancellationToken ct)
        => await uow.Families.Where(x => x.FatherId != null && x.Father.Mobile == mobile).OrderBy(x => x.Id)
               .Select(x => x.FatherId).FirstOrDefaultAsync(ct)
           ?? await uow.Families.Where(x => x.MotherId != null && x.Mother.Mobile == mobile).OrderBy(x => x.Id)
               .Select(x => x.MotherId).FirstOrDefaultAsync(ct);

    private static Family NewFamily(CleanPeople p, long? discoveryMethodId)
    {
        var person = new Person
        {
            FirstName = p.Parent.FirstName,
            LastName = p.Parent.LastName,
            Gender = p.Parent.Gender,
            BirthDate = p.Parent.BirthDate,
            BirthDateMiladi = p.Parent.BirthDateMiladi,
            Mobile = p.Parent.Mobile
        };
        var family = new Family
        {
            Title = p.Child is null ? $"{p.Parent.FirstName} {p.Parent.LastName}" : $"{p.Child.FirstName} {p.Child.LastName}",
            Active = true,
            Address = "",
            DiscoveryMethodId = discoveryMethodId,
            Children = []
        };
        if (p.Parent.Gender == Gender.Male)
            family.Father = person;
        else
            family.Mother = person;
        if (p.Child is not null)
            family.Children.Add(new Child
            {
                FirstName = p.Child.FirstName,
                LastName = p.Child.LastName,
                Gender = p.Child.Gender,
                BirthDate = p.Child.BirthDate,
                BirthDateMiladi = p.Child.BirthDateMiladi
            });
        return family;
    }

    private static SiteSubmitData Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxJsonLength)
            return null;
        try { return JsonSerializer.Deserialize<SiteSubmitData>(json, Json); }
        catch (JsonException) { return null; }
    }
}

/// <summary>The state of one request by its tracking code. No names, mobiles or payment details.</summary>
public record GetSiteRequestStatusQuery(string Code) : IRequest<Result<SiteRequestStatusDto>>;

public sealed record SiteRequestStatusDto(
    string Status, string Date, string Start, string End, string Topic, string Hall, string Branch, string PaymentMethod, DateTime? ExpiresUtc);

public class GetSiteRequestStatusQueryHandler(IStudioUnitOfWork uow, TimeProvider time)
    : IRequestHandler<GetSiteRequestStatusQuery, Result<SiteRequestStatusDto>>
{
    public const string NotFoundMessage = "درخواستی با این کد پیدا نشد";

    public async Task<Result<SiteRequestStatusDto>> Handle(GetSiteRequestStatusQuery request, CancellationToken ct)
    {
        var code = request.Code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code) || code.Length != BookingRequest.CodeLength || !await SiteGate.IsOpenAsync(uow, ct))
            return Result<SiteRequestStatusDto>.NotFound(NotFoundMessage);

        var row = await (from r in uow.BookingRequests.AsNoTracking()
                         where r.PublicCode == code
                         join hall in uow.Items.AsNoTracking() on r.HallId equals hall.Id
                         join topic in uow.Items.AsNoTracking() on r.PhotoTopicId equals topic.Id
                         join branch in uow.Items.AsNoTracking() on hall.ParentId equals branch.Id into branches
                         from branch in branches.DefaultIfEmpty()
                         select new
                         {
                             r.Status, r.Date, r.Time, r.EndTime, r.PaymentMethod, r.ExpiresUtc, r.ScheduleId,
                             Topic = topic.Title, Hall = hall.Title, Branch = branch.Title,
                             Cancelled = r.ScheduleId != null && uow.Schedules.Any(s => s.Id == r.ScheduleId && s.IsCanceled)
                         }).FirstOrDefaultAsync(ct);
        if (row is null)
            return Result<SiteRequestStatusDto>.NotFound(NotFoundMessage);

        var now = time.GetUtcNow().UtcDateTime;
        var status = row.Status switch
        {
            BookingRequestStatus.Held when row.ExpiresUtc > now => SiteRequestStates.Held,
            BookingRequestStatus.Held or BookingRequestStatus.Released or BookingRequestStatus.Expired => SiteRequestStates.Expired,
            BookingRequestStatus.NeedsReschedule => SiteRequestStates.Reschedule,
            BookingRequestStatus.Rejected => SiteRequestStates.Cancelled,
            _ when row.Cancelled => SiteRequestStates.Cancelled,
            BookingRequestStatus.AwaitingPayment => SiteRequestStates.Payment,
            BookingRequestStatus.Confirmed => SiteRequestStates.Confirmed,
            _ => SiteRequestStates.Pending
        };
        return Result<SiteRequestStatusDto>.Ok(new SiteRequestStatusDto(status, row.Date, row.Time.ToString(@"hh\:mm"), row.EndTime.ToString(@"hh\:mm"),
            row.Topic, row.Hall, row.Branch, row.PaymentMethod switch { BookingPaymentMethod.Receipt => "receipt", BookingPaymentMethod.Gateway => "gateway", _ => "none" },
            status == SiteRequestStates.Held ? row.ExpiresUtc : null));
    }
}
