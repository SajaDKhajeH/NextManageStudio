using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Execution;
using Studio.Application.Features.StaffPay;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IStaffPayStore"/>
/// <remarks>Shares the request's <see cref="StudioDbContext"/>, so the tenant and soft-delete filters apply.</remarks>
public sealed class StaffPayStore(StudioDbContext db) : IStaffPayStore
{
    public Task<StaffPaySettings> SettingsAsync(CancellationToken ct) => db.Set<StaffPaySettings>().SingleOrDefaultAsync(ct);

    public Task<List<StaffPayRule>> RulesAsync(CancellationToken ct)
        => db.Set<StaffPayRule>().Where(x => x.RemovedAtUtc == null).OrderBy(x => x.EffectiveFrom).ToListAsync(ct);

    public Task<List<StaffPaySalaryRole>> SalaryRolesAsync(CancellationToken ct) => db.Set<StaffPaySalaryRole>().ToListAsync(ct);

    public Task<List<StaffPaySalary>> SalariesAsync(CancellationToken ct)
        => db.Set<StaffPaySalary>().Where(x => x.RemovedAtUtc == null).OrderBy(x => x.FromMonth).ToListAsync(ct);

    public Task<StaffPayManualAmount> ManualAmountAsync(StaffPayWork work, long sourceId, byte roleId, long userId, CancellationToken ct)
        => db.Set<StaffPayManualAmount>().SingleOrDefaultAsync(
            x => x.Work == work && x.SourceId == sourceId && x.RoleId == roleId && x.UserId == userId && x.RemovedAtUtc == null, ct);

    public async Task<bool> IsRoleUsedInAnyStudioAsync(byte roleId, CancellationToken ct)
        => await db.Set<StaffPayRule>().IgnoreQueryFilters().AnyAsync(x => x.RoleId == roleId, ct)
           || await db.Set<StaffPaySalaryRole>().IgnoreQueryFilters().AnyAsync(x => x.RoleId == roleId, ct)
           || await db.Set<StaffPaySalary>().IgnoreQueryFilters().AnyAsync(x => x.RoleId == roleId, ct)
           || await db.Set<StaffPayManualAmount>().IgnoreQueryFilters().AnyAsync(x => x.RoleId == roleId, ct);

    public void Add(object row) => db.Add(row);
    public void Delete(StaffPaySalaryRole row) => db.Remove(row);

    public async Task<PayWorld> WorldAsync(StaffPaySettings settings, bool isToman, string today, CancellationToken ct)
    {
        var start = settings.StartDate;
        static string Day(string value) => string.IsNullOrWhiteSpace(value) ? null : ExecutionRules.Normalize(value.ToEnglishNumber());

        static string DoneOn(DateTime? at) => at == null ? null : ExecutionRules.Day(at.Value);

        // The stored text sorts by day; the calculation compares the normalized days again.
        var times = db.Set<ProjectTime>().AsNoTracking().Where(x => x.Date.CompareTo(start) >= 0 && !x.Project.Deleted);
        var schedules = db.Set<Schedule>().AsNoTracking().Where(x => x.Date.CompareTo(start) >= 0 && !x.IsCanceled);
        var projectIds = times.Select(x => x.ProjectId);
        // An appointment that became a project belongs to it, whichever days the project has.
        var allProjects = db.Set<Project>().AsNoTracking()
            .Where(x => projectIds.Contains(x.Id) || schedules.Any(s => s.ProjectId == x.Id));

        var projects = await allProjects.Select(x => new
        {
            x.Id, Family = x.Family.Title, x.Code, x.StatusId, Step = x.Status.StepKey, x.IsFailed, x.DesignerStepId, x.EditorStepId, x.AlbumDesignerStepId
        }).ToListAsync(ct);
        var types = (await db.Set<ProjectProjectType>().AsNoTracking().Where(x => allProjects.Any(p => p.Id == x.ProjectId))
                .Join(db.Set<Item>(), x => x.ProjectTypeId, i => i.Id, (x, i) => new { x.ProjectId, i.Id, i.Priority }).ToListAsync(ct))
            .OrderBy(x => x.Priority).ThenBy(x => x.Id).ToLookup(x => x.ProjectId, x => x.Id);
        // What the office moves is the word of the studio for the whole project; the calculation needs to know the others only.
        var office = (await db.Set<UserRole>().AsNoTracking().Where(x => x.RoleId == (byte)Roles.Admin || x.RoleId == (byte)Roles.Secretary)
            .Select(x => x.UserId).ToListAsync(ct)).ToHashSet();
        var moves = (await db.Set<ProductionTransition>().AsNoTracking().Where(x => allProjects.Any(p => p.Id == x.ProjectId))
                .OrderBy(x => x.EnteredAtUtc).ThenBy(x => x.Id).Select(x => new { x.ProjectId, x.Kind, x.ToId, x.EnteredAtUtc, x.ChangedById }).ToListAsync(ct))
            .ToLookup(x => x.ProjectId, x => new PayMove(x.Kind switch
            {
                ProductionTransitionKind.PhotoStage => PayMoveKind.Photo,
                ProductionTransitionKind.VideoStage => PayMoveKind.Video,
                ProductionTransitionKind.AlbumStage => PayMoveKind.Album,
                _ => PayMoveKind.Status
            }, x.ToId, ExecutionRules.Day(x.EnteredAtUtc), x.ChangedById is { } by && !office.Contains(by) ? by : null));

        var timeRows = await times.Select(x => new { x.Id, x.ProjectId, x.ScheduleId, x.Date, x.StaffsActive, x.PhotosActive, x.VideosActive, x.AlbumActive })
            .ToDictionaryAsync(x => x.Id, ct);
        var staffs = await db.Set<ProjectStaff>().AsNoTracking().Where(x => times.Any(t => t.Id == x.ProjectTimeId && t.StaffsActive))
            .Join(db.Set<UserRole>().IgnoreQueryFilters().Where(r => r.TenantId == db.CurrentTenantId), x => x.StaffUserRoleId, r => r.Id,
                (x, r) => new { x.Id, x.ProjectTimeId, r.UserId, r.RoleId, x.Fee.Amount, x.Fee.IsToman, x.NoPay }).ToListAsync(ct);
        var photos = await db.Set<ProjectPhoto>().AsNoTracking().Where(x => times.Any(t => t.Id == x.ProjectTimeId && t.PhotosActive))
            .Select(x => new { x.Id, x.ProjectTimeId, x.DesignerId, x.SelectCount, x.DoneAtUtc }).ToListAsync(ct);
        var albums = await db.Set<ProjectAlbum>().AsNoTracking().Where(x => times.Any(t => t.Id == x.ProjectTimeId && t.AlbumActive))
            .Select(x => new { x.Id, x.ProjectTimeId, x.DesignerId, x.PageCount, x.ExtraPageCount, x.DoneAtUtc }).ToListAsync(ct);
        var videos = await db.Set<ProjectVideo>().AsNoTracking().Where(x => times.Any(t => t.Id == x.ProjectTimeId && t.VideosActive))
            .Select(x => new { x.Id, x.ProjectTimeId, x.EditorId, x.VideoLength, x.ClipTypeId, x.Title, x.DoneAtUtc }).ToListAsync(ct);
        var appointments = await schedules.Select(x => new
        {
            x.Id, x.ProjectId, x.Date, x.ReservationPersonnelId, x.CreationTime, x.PhotoTopicId, x.InvoiceId, x.RequiredGetDeposit, Family = x.Family.Title,
            // Booked by the customer on the website: nobody of the studio took it.
            Online = db.Set<BookingRequest>().Any(b => b.ScheduleId == x.Id),
            Deposit = db.Set<Transaction>().Where(t => t.ScheduleId == x.Id && t.PayRegard == PayRegards.ScheduleDeposit && !t.IsVoided).Sum(t => t.BesPrice - t.BedPrice),
            DepositOn = db.Set<Transaction>().Where(t => t.ScheduleId == x.Id && t.PayRegard == PayRegards.ScheduleDeposit && !t.IsVoided && t.BesPrice > 0)
                .OrderBy(t => t.MiladiDate).ThenBy(t => t.Id).Select(t => t.Date).FirstOrDefault()
        }).ToListAsync(ct);

        var invoiceQuery = db.Set<Invoice>().AsNoTracking().Where(x => !x.IsArchive
            && (allProjects.Any(p => p.Id == x.ProjectId) || schedules.Any(s => s.InvoiceId == x.Id)));
        var invoices = await invoiceQuery.Select(x => new { x.Id, x.ProjectId, x.InvoiceNumber, x.Date, x.SumPrice, x.SumDiscount, x.TaxPrice }).ToListAsync(ct);
        var receipts = (await db.Set<PaymentAllocation>().AsNoTracking()
                .Where(x => invoiceQuery.Any(i => i.Id == x.InvoiceId) && !x.Payment.IsVoided && !x.Payment.Deleted)
                .Select(x => new { InvoiceId = x.InvoiceId.Value, x.Payment.Date, x.Amount }).ToListAsync(ct))
            .ToLookup(x => x.InvoiceId, x => new PayReceipt(Day(x.Date), x.Amount));

        var steps = await db.Set<Item>().AsNoTracking()
            .Where(x => x.CategoryId == (short)Categories.DesignerSteps || x.CategoryId == (short)Categories.EditorSteps || x.CategoryId == (short)Categories.AlbumSteps)
            .ToDictionaryAsync(x => x.Id, x => (int)x.Priority, ct);
        // Failing is not progress, whatever its place in the list.
        var statuses = await db.Set<ProjectStatus>().AsNoTracking().Where(x => x.StepKey != ProjectStatuses.FailedFinished)
            .ToDictionaryAsync(x => x.Id, x => x.Priority, ct);
        var manual = (await db.Set<StaffPayManualAmount>().AsNoTracking().Where(x => x.RemovedAtUtc == null).ToListAsync(ct))
            .ToDictionary(x => (x.Work, x.SourceId, x.RoleId, x.UserId));
        var names = projects.ToDictionary(x => x.Id, x => string.IsNullOrWhiteSpace(x.Code) ? x.Family : $"{x.Family} ({x.Code})");

        PayWork ByHand(PayWork work)
            => work.UserId != null && manual.TryGetValue((work.Work, work.SourceId, work.RoleId, work.UserId.Value), out var amount)
                ? work with { Typed = amount.NoPay ? 0 : StaffPayText.Money(amount.Amount, amount.IsToman, isToman), NoPay = amount.NoPay, ManualReason = amount.Reason }
                : work;
        PayWork OfTime(long timeId, PaySource source, long id, StaffPayWork work, Roles role, long? userId)
        {
            var time = timeRows[timeId];
            var day = Day(time.Date);
            return new PayWork
            {
                Source = source, SourceId = id, Work = work, RoleId = (byte)role, UserId = userId, ProjectId = time.ProjectId, TimeId = timeId,
                ScheduleId = time.ScheduleId, Day = day, RateDay = day, TypeIds = [.. types[time.ProjectId]], Title = names.GetValueOrDefault(time.ProjectId)
            };
        }

        var photosOfTime = photos.ToLookup(x => x.ProjectTimeId, x => x.SelectCount);
        var works = new List<PayWork>();
        works.AddRange(staffs.Where(x => StaffPayCatalog.TeamWork((Roles)x.RoleId) != null
                                          && (x.NoPay || x.Amount > 0 || !StaffPayCatalog.TeamPayIsTypedOnly((Roles)x.RoleId))).Select(x =>
        {
            var work = StaffPayCatalog.TeamWork((Roles)x.RoleId);
            return OfTime(x.ProjectTimeId, PaySource.TeamRow, x.Id, work.Value, (Roles)x.RoleId, x.UserId) with
            {
                TeamRowId = x.Id, NoPay = x.NoPay, Typed = StaffPayText.Money(x.Amount, x.IsToman, isToman),
                Photos = photosOfTime[x.ProjectTimeId].Any(c => c != null) ? photosOfTime[x.ProjectTimeId].Sum() : null
            };
        }));
        works.AddRange(photos.Select(x => ByHand(OfTime(x.ProjectTimeId, PaySource.Photo, x.Id, StaffPayWork.Photo, Roles.Designer, x.DesignerId) with { Photos = x.SelectCount, DoneOn = DoneOn(x.DoneAtUtc) })));
        works.AddRange(albums.Select(x => ByHand(OfTime(x.ProjectTimeId, PaySource.Album, x.Id, StaffPayWork.Album, Roles.Designer, x.DesignerId) with
        { Sheets = x.PageCount == null && x.ExtraPageCount == null ? null : (x.PageCount ?? 0) + (x.ExtraPageCount ?? 0), DoneOn = DoneOn(x.DoneAtUtc) })));
        works.AddRange(videos.Select(x => ByHand(OfTime(x.ProjectTimeId, PaySource.Video, x.Id, StaffPayWork.Video, Roles.Editor, x.EditorId) with
        { Minutes = x.VideoLength, ClipTypeId = x.ClipTypeId, DoneOn = DoneOn(x.DoneAtUtc) })));
        works.AddRange(appointments.Where(x => x.ReservationPersonnelId != null || !x.Online).Select(x =>
        {
            var registered = x.CreationTime.ToShamsi();
            return ByHand(new PayWork
            {
                Source = PaySource.Appointment, SourceId = x.Id, ScheduleId = x.Id, Work = StaffPayWork.Appointment, RoleId = (byte)Roles.Reservation,
                UserId = x.ReservationPersonnelId, ProjectId = x.ProjectId != null && names.ContainsKey(x.ProjectId.Value) ? x.ProjectId : null, Day = Day(x.Date),
                // Taken before pay was introduced, held after it: the first rates apply.
                RegisteredOn = registered, RateDay = string.CompareOrdinal(registered, start) < 0 ? start : registered,
                TypeIds = [x.PhotoTopicId], Title = x.Family, InvoiceId = x.InvoiceId, DepositRequired = x.RequiredGetDeposit,
                DepositOn = x.Deposit > 0 ? Day(x.DepositOn) : null
            });
        }));

        return new PayWorld
        {
            Today = today, StartDate = start, PhotoDoneStepId = settings.PhotoDoneStepId, VideoDoneStepId = settings.VideoDoneStepId,
            AlbumDoneStepId = settings.AlbumDoneStepId, StepPriority = steps, StatusPriority = statuses, Works = works,
            Rules = (await db.Set<StaffPayRule>().AsNoTracking().Where(x => x.RemovedAtUtc == null).ToListAsync(ct)).Select(x => StaffPayText.ToRule(x, isToman)).ToList(),
            Projects = projects.ToDictionary(x => x.Id, x => new PayProject
            {
                Id = x.Id, Title = names[x.Id], StatusId = x.StatusId, Finished = x.Step == ProjectStatuses.SuccessFinished, Failed = x.IsFailed,
                PhotoStepId = x.DesignerStepId, VideoStepId = x.EditorStepId, AlbumStepId = x.AlbumDesignerStepId, Moves = [.. moves[x.Id]]
            }),
            Invoices = invoices.Select(x => new PayInvoice
            {
                Id = x.Id, ProjectId = x.ProjectId, Number = x.InvoiceNumber.ToString(), Day = Day(x.Date), Sum = x.SumPrice, Discount = x.SumDiscount, Tax = x.TaxPrice,
                Receipts = [.. receipts[x.Id]]
            }).ToList()
        };
    }
}
