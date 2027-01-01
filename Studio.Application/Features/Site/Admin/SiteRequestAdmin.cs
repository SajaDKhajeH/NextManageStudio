using System.Text.Json;
using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.Transactions;
using Studio.Application.Features.Transactions.Commands.CreatePayment;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Admin;

/// <summary>Which views of the requests inbox exist and what staff may do with a request in each state. Pure.</summary>
public static class SiteRequestRules
{
    public const string Unreviewed = "unreviewed";
    public const string Payment = "payment";
    public const string Confirmed = "confirmed";
    public const string Closed = "closed";
    public const string All = "all";

    public static BookingRequestStatus[] StatusesOf(string view) => view switch
    {
        Payment => [BookingRequestStatus.AwaitingPayment],
        Confirmed => [BookingRequestStatus.Confirmed],
        Closed => [BookingRequestStatus.Rejected, BookingRequestStatus.Expired],
        All => [BookingRequestStatus.PendingReview, BookingRequestStatus.NeedsReschedule, BookingRequestStatus.AwaitingPayment,
            BookingRequestStatus.Confirmed, BookingRequestStatus.Rejected, BookingRequestStatus.Expired],
        _ => [BookingRequestStatus.PendingReview, BookingRequestStatus.NeedsReschedule]
    };

    public static bool CanApprove(BookingRequestStatus s) => s == BookingRequestStatus.PendingReview;
    public static bool CanReject(BookingRequestStatus s) => s == BookingRequestStatus.PendingReview;
    public static bool CanResolve(BookingRequestStatus s) => s == BookingRequestStatus.NeedsReschedule;

    public static string Key(BookingRequestStatus s) => s switch
    {
        BookingRequestStatus.PendingReview => "review",
        BookingRequestStatus.NeedsReschedule => "reschedule",
        BookingRequestStatus.AwaitingPayment => "payment",
        BookingRequestStatus.Confirmed => "confirmed",
        BookingRequestStatus.Rejected => "rejected",
        BookingRequestStatus.Expired => "expired",
        _ => "other"
    };

    public static string MethodKey(BookingPaymentMethod? m) => m switch { BookingPaymentMethod.Receipt => "receipt", BookingPaymentMethod.Gateway => "gateway", _ => "none" };
}

/// <summary>Admin, or a Secretary holding the «درخواست‌های وب‌سایت» page. The frontend only hides the menu; every endpoint asks again.</summary>
public interface ISiteRequestAccess
{
    Task<bool> CanManageAsync(CancellationToken ct);
}

public sealed class SiteRequestAccess(IStudioUnitOfWork uow, ICurrentUserService currentUser) : ISiteRequestAccess
{
    public async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (currentUser.Role == Domain.Enums.Roles.Admin)
            return true;
        if (currentUser.Role != Domain.Enums.Roles.Secretary)
            return false;
        var userRoleId = currentUser.UserRoleId;
        return await uow.Permissions.AsNoTracking().AnyAsync(x => x.UserRoleId == userRoleId && x.PageId == (short)Pages.SiteRequests, ct);
    }
}

internal static class SiteRequestMessages
{
    public const string Denied = "دسترسی به درخواست‌های وب‌سایت ندارید";
    public const string NotFound = "درخواست پیدا نشد";
    public const string AlreadyHandled = "این درخواست قبلاً بررسی شده یا در این وضعیت قابل انجام نیست";
}

public sealed record SiteRequestListItemDto(
    long Id, string Code, string Status, string PaymentMethod, string Date, string Start, string Topic, string Hall,
    string FamilyTitle, string Mobile, decimal DepositAmount, bool HasReceipt, bool NewCustomer, DateTime? SubmittedUtc, long? ScheduleId,
    bool HasSample, long? FamilyId);

public sealed record SiteRequestListDto(List<SiteRequestListItemDto> Items, int TotalCount, bool HasNextPage, int Unreviewed);

public record GetSiteRequestsQuery(string View, int PageIndex = 0, int PageSize = 30) : IRequest<Result<SiteRequestListDto>>;

public class GetSiteRequestsQueryHandler(IStudioUnitOfWork uow, ISiteRequestAccess access) : IRequestHandler<GetSiteRequestsQuery, Result<SiteRequestListDto>>
{
    public async Task<Result<SiteRequestListDto>> Handle(GetSiteRequestsQuery q, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result<SiteRequestListDto>.Forbidden(SiteRequestMessages.Denied);
        var statuses = SiteRequestRules.StatusesOf(q.View);
        var size = Math.Clamp(q.PageSize, 1, 100);
        var index = Math.Max(0, q.PageIndex);
        var query = uow.BookingRequests.AsNoTracking().Where(x => statuses.Contains(x.Status));
        var total = await query.CountAsync(ct);
        var rows = await (from r in query.OrderByDescending(x => x.SubmittedUtc).ThenByDescending(x => x.Id).Skip(index * size).Take(size)
                          join hall in uow.Items.AsNoTracking() on r.HallId equals hall.Id
                          join topic in uow.Items.AsNoTracking() on r.PhotoTopicId equals topic.Id
                          join fam in uow.Families.AsNoTracking() on r.FamilyId equals fam.Id into fams
                          from fam in fams.DefaultIfEmpty()
                          select new
                          {
                              r.Id, r.PublicCode, r.Status, r.PaymentMethod, r.Date, r.Time, r.Mobile, r.DepositAmount, r.FamilyCreated,
                              r.SubmittedUtc, r.ScheduleId, Hall = hall.Title, Topic = topic.Title, FamilyId = (long?)fam.Id, Family = fam.Title,
                              HasReceipt = uow.BookingReceipts.Any(b => b.BookingRequestId == r.Id), r.SampleMediaId
                          }).ToListAsync(ct);
        var unreviewed = await uow.BookingRequests.AsNoTracking().CountAsync(
            x => x.Status == BookingRequestStatus.PendingReview || x.Status == BookingRequestStatus.NeedsReschedule, ct);
        return Result<SiteRequestListDto>.Ok(new SiteRequestListDto(
            rows.Select(r => new SiteRequestListItemDto(r.Id, r.PublicCode, SiteRequestRules.Key(r.Status), SiteRequestRules.MethodKey(r.PaymentMethod),
                r.Date, r.Time.ToString(@"hh\:mm"), r.Topic, r.Hall, r.Family ?? "", r.Mobile, r.DepositAmount, r.HasReceipt, r.FamilyCreated,
                r.SubmittedUtc, r.ScheduleId, r.SampleMediaId != null, r.FamilyId)).ToList(),
            total, (index + 1) * size < total, unreviewed));
    }
}

/// <summary>For the menu badge: how many requests wait for a person.</summary>
public record GetSiteRequestCountQuery : IRequest<Result<int>>;

public class GetSiteRequestCountQueryHandler(IStudioUnitOfWork uow, ISiteRequestAccess access) : IRequestHandler<GetSiteRequestCountQuery, Result<int>>
{
    public async Task<Result<int>> Handle(GetSiteRequestCountQuery request, CancellationToken ct)
        => !await access.CanManageAsync(ct)
            ? Result<int>.Forbidden(SiteRequestMessages.Denied)
            : Result<int>.Ok(await uow.BookingRequests.AsNoTracking().CountAsync(
                x => x.Status == BookingRequestStatus.PendingReview || x.Status == BookingRequestStatus.NeedsReschedule, ct));
}

public sealed record SitePersonView(string FirstName, string LastName, string BirthDate, string Gender, string Mobile);

/// <summary>What the customer typed against what the studio already has for that mobile: staff decides, the site never overwrites.</summary>
public sealed record SiteRequestDetailDto(
    SiteRequestListItemDto Item, SitePersonView Child, SitePersonView Parent, string ExistingParentName, bool ParentNameDiffers,
    string Branch, bool ScheduleCancelled, bool CanApprove, bool CanReject, bool CanResolve, string ReceiptType, int ReceiptSize);

public record GetSiteRequestQuery(long Id) : IRequest<Result<SiteRequestDetailDto>>;

public class GetSiteRequestQueryHandler(IStudioUnitOfWork uow, ISiteRequestAccess access) : IRequestHandler<GetSiteRequestQuery, Result<SiteRequestDetailDto>>
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    private sealed record Stored(SitePersonView Child, SitePersonView Parent);

    public async Task<Result<SiteRequestDetailDto>> Handle(GetSiteRequestQuery q, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result<SiteRequestDetailDto>.Forbidden(SiteRequestMessages.Denied);
        var r = await uow.BookingRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == q.Id && x.SubmittedUtc != null, ct);
        if (r is null)
            return Result<SiteRequestDetailDto>.NotFound(SiteRequestMessages.NotFound);

        Stored people = null;
        try { people = r.PeopleJson is null ? null : JsonSerializer.Deserialize<Stored>(r.PeopleJson, Json); } catch (JsonException) { }
        var hall = await uow.Items.AsNoTracking().FirstOrDefaultAsync(x => x.Id == r.HallId, ct);
        var topic = await uow.Items.AsNoTracking().Where(x => x.Id == r.PhotoTopicId).Select(x => x.Title).FirstOrDefaultAsync(ct);
        var branch = hall?.ParentId is { } pid ? await uow.Items.AsNoTracking().Where(x => x.Id == pid).Select(x => x.Title).FirstOrDefaultAsync(ct) : null;
        var family = r.FamilyId is { } fid
            ? await uow.Families.AsNoTracking().Where(x => x.Id == fid).Select(x => new
            {
                x.Title,
                Father = x.Father == null ? null : new { x.Father.FirstName, x.Father.LastName, x.Father.Mobile },
                Mother = x.Mother == null ? null : new { x.Mother.FirstName, x.Mother.LastName, x.Mother.Mobile }
            }).FirstOrDefaultAsync(ct)
            : null;
        var existing = family?.Father is { } f && f.Mobile == r.Mobile ? f : family?.Mother is { } m && m.Mobile == r.Mobile ? m : null;
        var existingName = existing is null ? "" : $"{existing.FirstName} {existing.LastName}".Trim();
        var typed = people?.Parent is null ? "" : $"{people.Parent.FirstName} {people.Parent.LastName}".Trim();
        // Only meaningful for a customer that already existed: a family the site just made carries exactly what was typed.
        var differs = !r.FamilyCreated && existingName.Length > 0 && !string.Equals(existingName, typed, StringComparison.Ordinal);
        var cancelled = r.ScheduleId is { } sid && await uow.Schedules.AsNoTracking().AnyAsync(x => x.Id == sid && x.IsCanceled, ct);
        var receipt = await uow.BookingReceipts.AsNoTracking().Where(x => x.BookingRequestId == r.Id).Select(x => new { x.ContentType, x.Size }).FirstOrDefaultAsync(ct);
        var item = new SiteRequestListItemDto(r.Id, r.PublicCode, SiteRequestRules.Key(r.Status), SiteRequestRules.MethodKey(r.PaymentMethod), r.Date,
            r.Time.ToString(@"hh\:mm"), topic ?? "", hall?.Title ?? "", family?.Title ?? "", r.Mobile, r.DepositAmount, receipt is not null,
            r.FamilyCreated, r.SubmittedUtc, r.ScheduleId, r.SampleMediaId != null, family == null ? null : r.FamilyId);
        return Result<SiteRequestDetailDto>.Ok(new SiteRequestDetailDto(item, people?.Child, people?.Parent, existingName, differs, branch ?? "", cancelled,
            SiteRequestRules.CanApprove(r.Status), SiteRequestRules.CanReject(r.Status), SiteRequestRules.CanResolve(r.Status),
            receipt?.ContentType, receipt?.Size ?? 0));
    }
}

public sealed record SiteReceiptFile(string ContentType, byte[] Content);

/// <summary>The receipt file, only for staff who may review requests. The controller serves it as a private, non-sniffed download.</summary>
public record GetSiteRequestReceiptQuery(long Id) : IRequest<Result<SiteReceiptFile>>;

public class GetSiteRequestReceiptQueryHandler(IStudioUnitOfWork uow, ISiteRequestAccess access) : IRequestHandler<GetSiteRequestReceiptQuery, Result<SiteReceiptFile>>
{
    public async Task<Result<SiteReceiptFile>> Handle(GetSiteRequestReceiptQuery q, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result<SiteReceiptFile>.Forbidden(SiteRequestMessages.Denied);
        var file = await uow.BookingReceipts.AsNoTracking().Where(x => x.BookingRequestId == q.Id).Select(x => new SiteReceiptFile(x.ContentType, x.Content)).FirstOrDefaultAsync(ct);
        return file is null ? Result<SiteReceiptFile>.NotFound(SiteRequestMessages.NotFound) : Result<SiteReceiptFile>.Ok(file);
    }
}

/// <summary>The sample photo the customer chose, for staff who may review requests; served even after the studio retired it.</summary>
public record GetSiteRequestSampleQuery(long Id) : IRequest<Result<SiteReceiptFile>>;

public class GetSiteRequestSampleQueryHandler(IStudioUnitOfWork uow, ISiteRequestAccess access) : IRequestHandler<GetSiteRequestSampleQuery, Result<SiteReceiptFile>>
{
    public async Task<Result<SiteReceiptFile>> Handle(GetSiteRequestSampleQuery q, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result<SiteReceiptFile>.Forbidden(SiteRequestMessages.Denied);
        var file = await (from r in uow.BookingRequests.AsNoTracking()
                          where r.Id == q.Id && r.SubmittedUtc != null
                          join m in uow.SiteMedias.AsNoTracking() on r.SampleMediaId equals m.Id
                          select new SiteReceiptFile(m.ContentType, m.Content)).FirstOrDefaultAsync(ct);
        return file is null ? Result<SiteReceiptFile>.NotFound(SiteRequestMessages.NotFound) : Result<SiteReceiptFile>.Ok(file);
    }
}

/// <summary>Moves a request from one status to another under the appointment's deposit lock; Moved is false when it was not in <c>from</c> (someone else got there first).</summary>
internal static class SiteRequestTransition
{
    public static async Task<(bool Moved, Result Saved)> TryAsync(IStudioUnitOfWork uow, int tenantId, long id, long scheduleId, BookingRequestStatus from, BookingRequestStatus to, CancellationToken ct)
    {
        var moved = false;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleDepositLock.For(tenantId, scheduleId), tct);
            var request = await uow.BookingRequests.FirstOrDefaultAsync(x => x.Id == id, tct);
            if (request is null || request.Status != from)
                return Result.Ok();
            request.Status = to;
            moved = true;
            return await uow.SaveChangesAsync(tct);
        }, ct);
        return (moved && saved.Success, saved);
    }
}

/// <summary>
/// Receipt accepted: the deposit is recorded through the existing payment path. Two people pressing «تأیید» at once make one payment:
/// the status change is one conditional UPDATE and only the one that changed the row goes on.
/// </summary>
public record ApproveSiteRequestCommand(long Id, long PayTypeId, long? CashBankId, string TrackingCode) : IRequest<Result>;

public class ApproveSiteRequestCommandHandler(IStudioUnitOfWork uow, ISender sender, ISiteRequestAccess access, ICurrentTenantService tenantService, TimeProvider time)
    : IRequestHandler<ApproveSiteRequestCommand, Result>
{
    public async Task<Result> Handle(ApproveSiteRequestCommand c, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result.Forbidden(SiteRequestMessages.Denied);
        if (c.TrackingCode is { Length: > 59 })
            return Result.Invalid("کد پیگیری بانکی حداکثر ۵۹ حرف است");
        if (!await uow.Items.AsNoTracking().AnyAsync(x => x.Id == c.PayTypeId && x.CategoryId == (short)Categories.PayType && x.Active, ct))
            return Result.Invalid("نحوه پرداخت معتبر نیست");
        if (c.CashBankId is { } bank && !await uow.Items.AsNoTracking().AnyAsync(x => x.Id == bank && x.CategoryId == (short)Categories.FundAndBank && x.Active, ct))
            return Result.Invalid("صندوق یا بانک معتبر نیست");

        var r = await uow.BookingRequests.AsNoTracking().Where(x => x.Id == c.Id).Select(x => new { x.Status, x.FamilyId, x.ScheduleId, x.DepositAmount, x.PublicCode }).FirstOrDefaultAsync(ct);
        if (r is null)
            return Result.NotFound(SiteRequestMessages.NotFound);
        if (!SiteRequestRules.CanApprove(r.Status) || r.FamilyId is null || r.ScheduleId is null)
            return Result.Conflict(SiteRequestMessages.AlreadyHandled);
        if (await uow.Schedules.AsNoTracking().AnyAsync(x => x.Id == r.ScheduleId && x.IsCanceled, ct))
            return Result.Conflict("نوبت این درخواست لغو شده است");

        var tenantId = tenantService.CurrentTenant.TenantId;
        var claim = await SiteRequestTransition.TryAsync(uow, tenantId, c.Id, r.ScheduleId.Value, BookingRequestStatus.PendingReview, BookingRequestStatus.Confirmed, ct);
        if (!claim.Saved.Success)
            return Result.Failed(claim.Saved.Message);
        if (!claim.Moved)
            return Result.Conflict(SiteRequestMessages.AlreadyHandled);

        var now = time.GetLocalNow().DateTime;
        var paid = await sender.Send(new CreatePaymentCommand
        {
            FamilyId = r.FamilyId, ScheduleId = r.ScheduleId, Price = r.DepositAmount, PayTypeId = c.PayTypeId, CashBankId = c.CashBankId,
            TrackingCode = c.TrackingCode, Desc = $"بیعانه رزرو از وب‌سایت · کد پیگیری {r.PublicCode}",
            Date = now.ToShamsi(), Time = now.ToString("HH:mm"), ShortUrlPaymentType = ShortUrlPaymentTypes.ScheduleDeposit
        }, ct);
        if (!paid.Success)
        {
            // Nothing was credited: put the request back so it can be approved again.
            await SiteRequestTransition.TryAsync(uow, tenantId, c.Id, r.ScheduleId.Value, BookingRequestStatus.Confirmed, BookingRequestStatus.PendingReview, CancellationToken.None);
            return Result.Failed(paid.Message);
        }
        return Result.Ok();
    }
}

/// <summary>Receipt refused: the appointment is cancelled with its own reason and the customer gets the «رد رسید» SMS (unless switched off); a family made only for this request goes away.</summary>
public record RejectSiteRequestCommand(long Id, string Reason) : IRequest<Result>;

public class RejectSiteRequestCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ISiteRequestAccess access)
    : IRequestHandler<RejectSiteRequestCommand, Result>
{
    public const string CauseTitle = "رد رسید (رزرو از وب‌سایت)";

    public async Task<Result> Handle(RejectSiteRequestCommand c, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result.Forbidden(SiteRequestMessages.Denied);
        if (c.Reason is { Length: > 300 })
            return Result.Invalid("توضیح حداکثر ۳۰۰ حرف است");
        var tenantId = tenantService.CurrentTenant.TenantId;
        var scheduleId = await uow.BookingRequests.AsNoTracking().Where(x => x.Id == c.Id).Select(x => x.ScheduleId).FirstOrDefaultAsync(ct);
        if (scheduleId is not { } sid)
            return Result.NotFound(SiteRequestMessages.NotFound);

        Result refusal = null;
        var saved = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleDepositLock.For(tenantId, sid), tct);
            var request = await uow.BookingRequests.FirstOrDefaultAsync(x => x.Id == c.Id, tct);
            if (request is null || !SiteRequestRules.CanReject(request.Status))
            {
                refusal = Result.Conflict(SiteRequestMessages.AlreadyHandled);
                return Result.Ok();
            }
            var schedule = await uow.Schedules.FirstAsync(x => x.Id == sid, tct);
            if (!schedule.IsCanceled)
            {
                schedule.IsCanceled = true;
                schedule.CancelTime = DateTime.Now;
                schedule.CancelDesc = string.IsNullOrWhiteSpace(c.Reason) ? "رسید توسط آتلیه رد شد" : c.Reason.Trim();
                schedule.CancelCauseId = await EnsureCauseAsync(tenantId, tct);
                schedule.CanceledById = SeedConstants.AdminId;
            }
            request.Status = BookingRequestStatus.Rejected;
            // The customer is told with the reason staff typed (if the studio keeps this message on).
            await SiteSmsStager.StageAsync(uow, await uow.SiteProfiles.AsNoTracking().FirstOrDefaultAsync(tct), SiteSmsEvent.ReceiptRejected,
                await SiteSmsStager.ContextAsync(uow, request, tct, c.Reason?.Trim()), DateTime.UtcNow, tct);
            if (request.FamilyCreated && request.FamilyId is { } familyId && !await HasOtherActivityAsync(familyId, sid, tct)
                && await uow.Families.FirstOrDefaultAsync(x => x.Id == familyId, tct) is { } family)
                uow.Families.Remove(family);
            return await uow.SaveChangesAsync(tct);
        }, ct);
        if (!saved.Success)
            return Result.Failed(saved.Message);
        return refusal ?? Result.Ok();
    }

    private async Task<bool> HasOtherActivityAsync(long familyId, long scheduleId, CancellationToken ct)
        => await uow.Schedules.AnyAsync(x => x.FamilyId == familyId && x.Id != scheduleId, ct)
           || await uow.Invoices.AnyAsync(x => x.FamilyId == familyId, ct)
           || await uow.Projects.AnyAsync(x => x.FamilyId == familyId, ct)
           || await uow.Transactions.AnyAsync(x => x.FamilyId == familyId, ct);

    private async Task<long> EnsureCauseAsync(int tenantId, CancellationToken ct)
    {
        await uow.AcquireExclusiveLockAsync($"site-cancel-cause:{tenantId}", ct);
        var existing = await uow.Items.Where(x => x.CategoryId == (short)Categories.ScheduleCancelationReason && x.Title == CauseTitle).Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
        if (existing is { } id)
            return id;
        var item = new Item(CauseTitle) { CategoryId = (short)Categories.ScheduleCancelationReason, Active = true, TenantId = tenantId };
        uow.Items.Add(item);
        await uow.SaveChangesAsync(ct);
        return item.Id;
    }
}

/// <summary>After staff moved the appointment of a «paid but the time was gone» request, the request is done.</summary>
public record ResolveSiteRequestCommand(long Id) : IRequest<Result>;

public class ResolveSiteRequestCommandHandler(IStudioUnitOfWork uow, ISiteRequestAccess access) : IRequestHandler<ResolveSiteRequestCommand, Result>
{
    public async Task<Result> Handle(ResolveSiteRequestCommand c, CancellationToken ct)
    {
        if (!await access.CanManageAsync(ct))
            return Result.Forbidden(SiteRequestMessages.Denied);
        var scheduleId = await uow.BookingRequests.AsNoTracking().Where(x => x.Id == c.Id).Select(x => x.ScheduleId).FirstOrDefaultAsync(ct);
        if (scheduleId is { } sid && await uow.Schedules.AsNoTracking().AnyAsync(x => x.Id == sid && x.IsCanceled, ct))
            return Result.Conflict("ابتدا نوبت را در زمان جدید فعال یا جابه‌جا کنید");
        var request = await uow.BookingRequests.FirstOrDefaultAsync(x => x.Id == c.Id && x.Status == BookingRequestStatus.NeedsReschedule, ct);
        if (request is null)
            return Result.Conflict(SiteRequestMessages.AlreadyHandled);
        request.Status = BookingRequestStatus.Confirmed;
        return await uow.SaveChangesAsync(ct);
    }
}
