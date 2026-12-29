using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Finance.Ledger;
using Studio.Application.Features.ProjectPhotos;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerPanel;

using ProjectStatuses = Studio.Domain.Enums.ProjectStatuses;

/// <summary>Everything the customer panel shows, for the family of the token's owner only (no id comes from the request).</summary>
public sealed record GetCustomerPanelQuery : IRequest<Result<CustomerPanelDto>>;

public sealed class GetCustomerPanelQueryHandler(
    IStudioUnitOfWork uow, ICurrentUserService currentUser, ICurrentTenantService tenant, TimeProvider timeProvider, IProjectPhotoStore photoStore)
    : IRequestHandler<GetCustomerPanelQuery, Result<CustomerPanelDto>>
{
    /// <summary>What a customer reads instead of the studio's own name for a failed project.</summary>
    public const string StoppedTitle = "متوقف شده";

    public async Task<Result<CustomerPanelDto>> Handle(GetCustomerPanelQuery request, CancellationToken ct)
    {
        var personId = currentUser.UserId;
        var family = await CustomerFamily.Of(uow, personId)
            .Select(x => new
            {
                x.Id,
                Name = x.FatherId == personId ? x.Father.FirstName + " " + x.Father.LastName : x.Mother.FirstName + " " + x.Mother.LastName
            })
            .FirstOrDefaultAsync(ct);
        if (family == null)
            return Result<CustomerPanelDto>.NotFound("اطلاعات مشتری یافت نشد!");

        var tenantId = tenant.CurrentTenant.TenantId;
        var now = AlertTime.ToTehran(timeProvider.GetUtcNow().UtcDateTime);
        var ledger = await FamilyLedgerReader.LoadAsync(uow, family.Id, ct);
        var net = CustomerBalanceRules.Whole(ledger.Net);
        var photoCounts = await photoStore.CountsOfFamilyAsync(family.Id, ct);
        var photosLocked = photoCounts.Count > 0 && await CustomerPhotoGate.IsLockedAsync(uow, family.Id, ct);
        if (photosLocked)
            photoCounts.Clear();
        var hasGateway = await uow.Settings.AsNoTracking()
            .AnyAsync(x => x.TenantId == tenantId && x.Key == SettingKeys.PaymentGatewayName && x.Value != null && x.Value != "", ct);

        return Result<CustomerPanelDto>.Ok(new CustomerPanelDto
        {
            CustomerName = family.Name?.Trim(),
            Currency = CustomerBalanceRules.CurrencyLabel(await CustomerBalanceReader.IsTomanAsync(uow, tenantId, ct)),
            Debt = Math.Max(0, net),
            Credit = Math.Max(0, -net),
            CanPayOnline = hasGateway && net > 0,
            PhotosLocked = photosLocked,
            Appointments = await AppointmentsAsync(family.Id, now, ct),
            Projects = await ProjectsAsync(family.Id, ledger, photoCounts, ct),
            Invoices = await InvoicesAsync(family.Id, ledger, ct),
            Payments = Payments(ledger)
        });
    }

    private static string Clock(TimeSpan? time) => time?.ToString(@"hh\:mm");

    // ── Appointments ───────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<List<CustomerAppointmentDto>> AppointmentsAsync(long familyId, DateTime now, CancellationToken ct)
    {
        var items = await uow.Schedules.AsNoTracking().Where(s => s.FamilyId == familyId)
            .Select(s => new
            {
                s.Id, s.Date, s.Time, s.EndTime, Topic = s.PhotoTopic.Title, s.LocationId, Location = s.Location.Title,
                Hall = s.Hall.Title, s.IsCanceled, s.RequiredGetDeposit
            })
            .ToListAsync(ct);
        if (items.Count == 0)
            return [];

        var paid = (await uow.Transactions.AsNoTracking()
                .Where(t => t.FamilyId == familyId && t.ScheduleId != null && t.PayRegard == PayRegards.ScheduleDeposit
                            && !t.IsVoided && t.VoidOfTransactionId == null && t.BesPrice > 0)
                .Select(t => t.ScheduleId.Value)
                .ToListAsync(ct))
            .ToHashSet();
        var scheduleIds = items.Select(x => x.Id).ToList();
        var inReview = (await uow.BookingRequests.AsNoTracking()
                .Where(r => r.ScheduleId != null && scheduleIds.Contains(r.ScheduleId.Value) && r.Status == BookingRequestStatus.PendingReview)
                .Select(r => r.ScheduleId.Value)
                .ToListAsync(ct))
            .ToHashSet();
        var branchIds = items.Where(x => x.LocationId != null).Select(x => x.LocationId.Value).Distinct().ToList();
        var profiles = (await uow.LocationProfiles.AsNoTracking().Where(p => branchIds.Contains(p.ItemId)).ToListAsync(ct))
            .ToLookup(p => p.ItemId);

        var today = now.ToShamsi();
        var clock = now.TimeOfDay;
        var rows = items.Select(s =>
        {
            // Over once its end (else its start) has passed; without a time it lasts the whole day.
            var day = string.CompareOrdinal(s.Date, today);
            var isPast = day < 0 || day == 0 && (s.EndTime ?? s.Time) is { } end && end < clock;
            var profile = s.LocationId is { } branch ? profiles[branch].FirstOrDefault() : null;
            return (Sort: (s.Date, s.Time ?? TimeSpan.Zero, s.Id), Row: new CustomerAppointmentDto
            {
                Id = s.Id,
                Topic = s.Topic,
                Date = s.Date,
                Time = Clock(s.Time),
                EndTime = Clock(s.EndTime),
                Branch = s.Location,
                Hall = s.Hall,
                City = profile?.City,
                Address = profile?.Address,
                State = s.IsCanceled ? CustomerAppointmentStates.Canceled
                    : isPast ? CustomerAppointmentStates.Past
                    : inReview.Contains(s.Id) ? CustomerAppointmentStates.AwaitingReview
                    : s.RequiredGetDeposit && !paid.Contains(s.Id) ? CustomerAppointmentStates.AwaitingDeposit
                    : CustomerAppointmentStates.Confirmed
            });
        }).ToList();

        // The nearest one on top, then the history, newest first.
        return rows.Where(r => CustomerAppointmentStates.IsUpcoming(r.Row.State)).OrderBy(r => r.Sort)
            .Concat(rows.Where(r => !CustomerAppointmentStates.IsUpcoming(r.Row.State)).OrderByDescending(r => r.Sort))
            .Select(r => r.Row).ToList();
    }

    // ── Projects ───────────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<List<CustomerPanelProjectDto>> ProjectsAsync(
        long familyId, FamilyLedger ledger, Dictionary<long, int> photoCounts, CancellationToken ct)
    {
        var projects = await uow.Projects.AsNoTracking().Where(p => p.FamilyId == familyId)
            .OrderByDescending(p => p.CreationTime).ThenByDescending(p => p.Id)
            .Select(p => new { p.Id, p.Code, p.Title, p.IsFailed, Status = p.Status.Title, p.Status.StepKey })
            .ToListAsync(ct);
        if (projects.Count == 0)
            return [];

        var times = (await uow.ProjectTimes.AsNoTracking().Where(t => t.Project.FamilyId == familyId)
                .OrderBy(t => t.Date).ThenBy(t => t.Time).ThenBy(t => t.Id)
                .Select(t => new { t.ProjectId, t.Date, t.Time, Location = t.Location.Title, Hall = t.Hall.Title })
                .ToListAsync(ct))
            .ToLookup(t => t.ProjectId);

        // Only sections switched on in the time.
        var photos = await uow.ProjectPhotos.AsNoTracking()
            .Where(x => x.ProjectTime.Project.FamilyId == familyId && x.ProjectTime.PhotosActive)
            .Select(x => new { x.ProjectTime.ProjectId, Due = x.DeliveryDate, Done = x.DoneAtUtc != null })
            .ToListAsync(ct);
        var videos = await uow.ProjectVideos.AsNoTracking()
            .Where(x => x.ProjectTime.Project.FamilyId == familyId && x.ProjectTime.VideosActive)
            .Select(x => new { x.ProjectTime.ProjectId, Due = x.DeliveryDate, Done = x.DoneAtUtc != null })
            .ToListAsync(ct);
        var albums = await uow.ProjectAlbums.AsNoTracking()
            .Where(x => x.ProjectTime.Project.FamilyId == familyId && x.ProjectTime.AlbumActive)
            .Select(x => new { x.ProjectTime.ProjectId, Due = x.DeliveryDate, Done = x.DoneAtUtc != null })
            .ToListAsync(ct);
        var due = photos.Select(x => (x.ProjectId, x.Due, x.Done))
            .Concat(videos.Select(x => (x.ProjectId, x.Due, x.Done)))
            .Concat(albums.Select(x => (x.ProjectId, x.Due, x.Done)))
            .Where(x => !string.IsNullOrWhiteSpace(x.Due))
            .ToLookup(x => x.ProjectId);

        return projects.Select(p =>
        {
            var state = p.IsFailed || p.StepKey == ProjectStatuses.FailedFinished ? "stopped"
                : p.StepKey == ProjectStatuses.SuccessFinished ? "done" : "active";
            // Always shown, also after it has passed (the owner's decision): of the work still open, else of all of it.
            var open = state == "active" ? due[p.Id].Where(x => !x.Done).ToList() : [];
            var last = (open.Count > 0 ? open : due[p.Id]).Select(x => x.Due).Max(StringComparer.Ordinal);
            return new CustomerPanelProjectDto
            {
                Id = p.Id,
                Code = p.Code,
                Title = ProjectTitle(ledger, p.Id) ?? p.Title,
                Status = state == "stopped" ? StoppedTitle : p.Status,
                State = state,
                DeliveryDate = last,
                Balance = CustomerBalanceRules.Whole(ledger.ProjectBalance(p.Id)),
                PhotoCount = photoCounts.GetValueOrDefault(p.Id),
                Times = times[p.Id].Select(t => new CustomerProjectTimeDto
                {
                    Date = t.Date, Time = Clock(t.Time), Branch = t.Location, Hall = t.Hall
                }).ToList()
            };
        }).ToList();
    }

    private static string ProjectTitle(FamilyLedger ledger, long? projectId)
        => projectId is { } id && ledger.ProjectInfo(id)?.Title is { Length: > 0 } title ? title : null;

    // ── Finance ────────────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<List<CustomerInvoiceDto>> InvoicesAsync(long familyId, FamilyLedger ledger, CancellationToken ct)
    {
        var guids = await uow.Invoices.AsNoTracking().Where(i => i.FamilyId == familyId)
            .Select(i => new { i.Id, i.Guid })
            .ToDictionaryAsync(i => i.Id, i => i.Guid, ct);
        return ledger.Invoices.Reverse().Where(i => guids.ContainsKey(i.Id)).Select(i => new CustomerInvoiceDto
        {
            Guid = guids[i.Id],
            Number = i.Code,
            Date = i.Info.Date,
            Project = ProjectTitle(ledger, i.ProjectId),
            Payable = CustomerBalanceRules.Whole(i.Payable),
            Paid = CustomerBalanceRules.Whole(i.Paid),
            Balance = CustomerBalanceRules.Whole(i.Balance)
        }).ToList();
    }

    /// <summary>Money received and money paid back. A voided payment and the row that cancels it are both left out.</summary>
    private static List<CustomerPaymentDto> Payments(FamilyLedger ledger)
        => ledger.Rows
            .Where(r => r.IsReceipt || r.PayRegard == PayRegards.CreditRefund && !r.IsVoided && r.VoidOfId == null)
            .OrderByDescending(r => r.Date, StringComparer.Ordinal).ThenByDescending(r => r.Id)
            .Select(r => new CustomerPaymentDto
            {
                Date = r.Date,
                Kind = r.PayRegard == PayRegards.CreditRefund ? "refund" : r.PayRegard == PayRegards.ScheduleDeposit ? "deposit" : "payment",
                Method = r.PayType,
                Project = ProjectTitle(ledger, r.ProjectId),
                Amount = CustomerBalanceRules.Whole(Math.Abs(r.Bed - r.Bes))
            }).ToList();
}
