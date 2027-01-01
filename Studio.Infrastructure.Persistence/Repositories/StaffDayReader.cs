using Microsoft.EntityFrameworkCore;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Cheques;
using Studio.Application.Features.MyDesk;
using Studio.Application.Features.StaffDay;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Entities.StaffWork;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using System.Globalization;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <summary>
/// The day of the staff, read from what the tables already keep and from <see cref="StaffEdit"/>. One query per source, none per
/// person. Creation times are server-local and the newer tables UTC, so every window is asked in its own base.
/// </summary>
public sealed class StaffDayReader(StudioDbContext db) : IStaffDayReader
{
    /// <summary>A website request writes its customer, case and message together.</summary>
    private static readonly TimeSpan SameRequest = TimeSpan.FromMinutes(1);
    private static readonly byte[] DeskRoles = [(byte)Roles.Photographer, (byte)Roles.Videographer];

    private readonly List<StaffAct> _acts = [];

    public async Task<StaffDayFacts> ReadAsync(StaffDayScope scope, CancellationToken ct)
    {
        _acts.Clear();
        await AppointmentsAsync(scope, ct);
        await MoneyAsync(scope, ct);
        await CustomersAsync(scope, ct);
        await ProjectsAsync(scope, ct);
        await PreparationAsync(scope, ct);
        await ChequesAsync(scope, ct);
        await EditsAsync(scope, ct);
        await ProgrammeAsync(scope, ct);

        var people = await PeopleAsync(ct);
        var since = await db.Set<StaffEdit>().AsNoTracking().MinAsync(x => (DateTime?)x.AtUtc, ct);
        return new StaffDayFacts(people, await PresenceAsync(scope, ct), _acts, since);
    }

    private static DateTime Utc(DateTime local) => AlertTime.FromServerLocal(local);

    private static string Words(params string[] parts) => string.Join("، ", parts.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));

    private static string Clock(TimeSpan? time) => time is { } t ? $"ساعت {t:hh\\:mm}" : null;

    #region What was recorded

    private async Task AppointmentsAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromLocal, s.ToLocal);
        // A booking of the website is the customer's, also when the office confirms it.
        var booked = await db.Set<Schedule>().AsNoTracking()
            .Where(x => x.CreationTime >= from && x.CreationTime < to && !db.Set<BookingRequest>().Any(b => b.ScheduleId == x.Id))
            .Select(x => new { UserId = x.SchedulerId ?? x.CreatedById, x.CreationTime, x.Id, Type = x.PhotoTopic.Title, Hall = x.Hall.Title, x.Date, x.Time, x.FamilyId, Customer = x.Family.Title, x.ProjectId, Code = x.Project.Code })
            .ToListAsync(ct);
        _acts.AddRange(booked.Select(x => new StaffAct(x.UserId, Utc(x.CreationTime), StaffActKind.Appointment)
        {
            SubjectId = x.Id, Name = x.Type, Text = Words(x.Date, Clock(x.Time), x.Hall), FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
        }));

        var cancelled = await db.Set<Schedule>().AsNoTracking()
            .Where(x => x.IsCanceled && x.CanceledById != null && x.CancelTime >= from && x.CancelTime < to)
            .Select(x => new { x.Id, UserId = x.CanceledById.Value, At = x.CancelTime.Value, Type = x.PhotoTopic.Title, x.Date, x.Time, Cause = x.CancelCause.Title, x.CancelDesc, x.FamilyId, Customer = x.Family.Title, x.ProjectId, Code = x.Project.Code })
            .ToListAsync(ct);
        _acts.AddRange(cancelled.Select(x => new StaffAct(x.UserId, Utc(x.At), StaffActKind.Cancel)
        {
            SubjectId = x.Id, Name = x.Type, Text = Words(x.Date, Clock(x.Time), x.Cause is null ? null : $"علت: {x.Cause}", x.CancelDesc),
            FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
        }));
    }

    private async Task MoneyAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromLocal, s.ToLocal);
        var invoices = await db.Set<Invoice>().AsNoTracking().Where(x => x.CreationTime >= from && x.CreationTime < to)
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, x.InvoiceNumber, Final = x.SumPrice + x.TaxPrice - x.SumDiscount, x.FamilyId, Customer = x.Family.Title, x.ProjectId, Code = x.Project.Code })
            .ToListAsync(ct);
        _acts.AddRange(invoices.Select(x => new StaffAct(x.CreatedById, Utc(x.CreationTime), StaffActKind.Invoice)
        {
            SubjectId = x.Id, Name = $"{x.InvoiceNumber}", Amount = x.Final, FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
        }));

        // Online payments are the customer's own, and the payment of a cheque is told by the cheque.
        var payments = await db.Set<Transaction>().AsNoTracking()
            .Where(x => x.CreationTime >= from && x.CreationTime < to && x.OnlinePaymentId == null && x.VoidOfTransactionId == null
                && (x.PayRegard == PayRegards.CustomerPay || x.PayRegard == PayRegards.ScheduleDeposit || x.PayRegard == PayRegards.CreditRefund)
                && !db.Set<Cheque>().Any(c => c.PaymentTransactionId == x.Id || c.ReversalTransactionId == x.Id))
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, x.PayRegard, x.BesPrice, x.BedPrice, Type = x.PayType.Title, x.FamilyId, Customer = x.Family.Title, x.ProjectId, Code = x.Project.Code })
            .ToListAsync(ct);
        _acts.AddRange(payments.Select(x =>
        {
            var refund = x.PayRegard == PayRegards.CreditRefund;
            return new StaffAct(x.CreatedById, Utc(x.CreationTime), refund ? StaffActKind.Refund : StaffActKind.Receipt)
            {
                SubjectId = x.Id, Name = x.PayRegard == PayRegards.ScheduleDeposit ? "بیعانه" : "دریافت وجه", Amount = refund ? x.BedPrice : x.BesPrice, Text = x.Type,
                FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
            };
        }));

        var costs = await db.Set<Cost>().AsNoTracking().Where(x => x.CreationTime >= from && x.CreationTime < to)
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, Type = x.ExpenseType.Title, x.Price, x.Description, x.ProjectId, Code = x.Project.Code }).ToListAsync(ct);
        _acts.AddRange(costs.Select(x => new StaffAct(x.CreatedById, Utc(x.CreationTime), StaffActKind.Cost)
        {
            SubjectId = x.Id, Name = x.Type, Amount = x.Price, Text = x.Description, ProjectId = x.ProjectId, ProjectCode = x.Code
        }));
    }

    private async Task CustomersAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromLocal, s.ToLocal);
        // Requests of the website are written in the name of the person in charge; they are not that person's work.
        var (leadFrom, leadTo) = (s.FromUtc - SameRequest, s.ToUtc + SameRequest);
        var leads = await db.Set<SiteLead>().AsNoTracking().Where(x => x.CreatedUtc >= leadFrom && x.CreatedUtc < leadTo)
            .Select(x => new { x.FamilyId, x.TrackId, x.CreatedUtc }).ToListAsync(ct);
        bool FromWebsite(long? family, long? track, DateTime atUtc)
            => leads.Exists(x => (x.FamilyId == family || x.TrackId == track) && (x.CreatedUtc - atUtc).Duration() <= SameRequest);

        var families = await db.Set<Family>().AsNoTracking()
            .Where(x => x.CreationTime >= from && x.CreationTime < to && !db.Set<BookingRequest>().Any(b => b.FamilyCreated && b.FamilyId == x.Id))
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, x.Title }).ToListAsync(ct);
        _acts.AddRange(families.Where(x => !FromWebsite(x.Id, null, Utc(x.CreationTime)))
            .Select(x => new StaffAct(x.CreatedById, Utc(x.CreationTime), StaffActKind.Customer) { SubjectId = x.Id, FamilyId = x.Id, Customer = x.Title }));

        var followups = await db.Set<TrackDetail>().AsNoTracking().Where(x => x.CreationTime >= from && x.CreationTime < to)
            .Select(x => new { x.Id, x.TrackId, x.CreatedById, x.CreationTime, Type = x.Track.Type.Title, x.Desc, x.NextDate, x.Track.FamilyId, Customer = x.Track.Family.Title }).ToListAsync(ct);
        _acts.AddRange(followups.Where(x => !FromWebsite(null, x.TrackId, Utc(x.CreationTime)))
            .Select(x => new StaffAct(x.CreatedById, Utc(x.CreationTime), StaffActKind.Followup)
            {
                SubjectId = x.TrackId, Name = x.Type, Text = Words(x.Desc, string.IsNullOrWhiteSpace(x.NextDate) ? null : $"پیگیری بعدی: {x.NextDate}"), FamilyId = x.FamilyId, Customer = x.Customer
            }));

        var closed = await db.Set<Track>().AsNoTracking().Where(x => x.IsCaseClosed && x.ClosedById != null && x.ClosedTime >= from && x.ClosedTime < to)
            .Select(x => new { x.Id, UserId = x.ClosedById.Value, At = x.ClosedTime.Value, Type = x.Type.Title, x.CloseSuccess, Reason = x.CloseReason.Title, x.FamilyId, Customer = x.Family.Title }).ToListAsync(ct);
        _acts.AddRange(closed.Select(x => new StaffAct(x.UserId, Utc(x.At), StaffActKind.FollowupClosed)
        {
            SubjectId = x.Id, Name = x.Type, Text = Words(x.CloseSuccess ? "موفق" : "ناموفق", x.Reason), FamilyId = x.FamilyId, Customer = x.Customer
        }));
    }

    private async Task ProjectsAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to, fromUtc, toUtc) = (s.FromLocal, s.ToLocal, s.FromUtc, s.ToUtc);
        var projects = await db.Set<Project>().AsNoTracking()
            .Where(x => x.CreationTime >= from && x.CreationTime < to && !db.Set<FlowRun>().Any(r => r.CreatedProject && r.ProjectId == x.Id))
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, x.Code, x.Title, x.FamilyId, Customer = x.Family.Title }).ToListAsync(ct);
        _acts.AddRange(projects.Select(x => new StaffAct(x.CreatedById, Utc(x.CreationTime), StaffActKind.Project)
        {
            SubjectId = x.Id, ProjectId = x.Id, ProjectCode = x.Code, Text = x.Title, FamilyId = x.FamilyId, Customer = x.Customer
        }));

        var notes = await db.Set<ProjectDesc>().AsNoTracking().Where(x => x.CreationTime >= from && x.CreationTime < to)
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, x.Desc, x.ProjectId, x.Project.Code, x.Project.FamilyId, Customer = x.Project.Family.Title }).ToListAsync(ct);
        _acts.AddRange(notes.Select(x => new StaffAct(x.CreatedById, Utc(x.CreationTime), StaffActKind.Note)
        {
            SubjectId = x.Id, Text = x.Desc, ProjectId = x.ProjectId, ProjectCode = x.Code, FamilyId = x.FamilyId, Customer = x.Customer
        }));

        var photos = await db.Set<ProjectPhotoFile>().AsNoTracking().Where(x => x.Ready && x.UploadedAtUtc >= fromUtc && x.UploadedAtUtc < toUtc)
            .GroupBy(x => new { x.UploadedById, x.ProjectId, x.Project.Code, x.Project.FamilyId, x.Project.Family.Title })
            .Select(g => new { g.Key, Count = g.Count(), Last = g.Max(x => x.UploadedAtUtc) }).ToListAsync(ct);
        _acts.AddRange(photos.Select(x => new StaffAct(x.Key.UploadedById, x.Last, StaffActKind.Photos)
        {
            SubjectId = x.Key.ProjectId, Count = x.Count, ProjectId = x.Key.ProjectId, ProjectCode = x.Key.Code, FamilyId = x.Key.FamilyId, Customer = x.Key.Title
        }));
    }

    #endregion

    #region Preparation

    private async Task PreparationAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromUtc, s.ToUtc);
        var moves = await db.Set<ProductionTransition>().AsNoTracking().Where(x => x.EnteredAtUtc >= from && x.EnteredAtUtc < to && x.ChangedById != null)
            .Select(x => new { x.Id, x.Kind, x.FromId, x.ToId, At = x.EnteredAtUtc, UserId = x.ChangedById.Value, x.ProjectId, x.Project.Code, x.Project.FamilyId, Customer = x.Project.Family.Title }).ToListAsync(ct);
        if (moves.Count > 0)
        {
            short[] boards = [(short)Categories.DesignerSteps, (short)Categories.EditorSteps, (short)Categories.AlbumSteps];
            // A step that was deleted later still has to be named.
            var steps = (await db.Set<Item>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == db.CurrentTenantId && boards.Contains(x.CategoryId))
                .Select(x => new { x.Id, x.Title, x.Priority, x.CategoryId, x.Deleted }).ToListAsync(ct)).ToDictionary(x => x.Id);
            var last = steps.Values.Where(x => !x.Deleted).GroupBy(x => x.CategoryId).Select(g => g.MaxBy(x => x.Priority).Id).ToHashSet();
            var statuses = (await db.Set<ProjectStatus>().IgnoreQueryFilters().AsNoTracking().Where(x => x.TenantId == db.CurrentTenantId)
                .Select(x => new { x.Id, x.Title }).ToListAsync(ct)).ToDictionary(x => x.Id, x => x.Title);
            foreach (var x in moves)
            {
                var status = x.Kind == ProductionTransitionKind.ProjectStatus;
                if (status && x.FromId is null)
                    continue;
                var (before, after) = (steps.GetValueOrDefault(x.FromId ?? 0), steps.GetValueOrDefault(x.ToId ?? 0));
                var kind = status ? StaffActKind.Status : x.ToId is { } target && last.Contains(target) ? StaffActKind.Done : StaffActKind.Step;
                _acts.Add(new StaffAct(x.UserId, x.At, kind)
                {
                    SubjectId = x.Id, Board = x.Kind, FromId = x.FromId, Backward = before != null && after != null && after.Priority < before.Priority,
                    From = status ? statuses.GetValueOrDefault(x.FromId ?? 0) : before?.Title, To = status ? statuses.GetValueOrDefault(x.ToId ?? 0) : after?.Title,
                    ProjectId = x.ProjectId, ProjectCode = x.Code, FamilyId = x.FamilyId, Customer = x.Customer
                });
            }
        }

        var returns = await db.Set<ProjectReturn>().AsNoTracking().Where(x => x.AtUtc >= from && x.AtUtc < to)
            .Select(x => new { x.Id, x.Kind, x.FromId, x.FromTitle, x.ToTitle, x.Reason, x.IsCorrection, x.AtUtc, x.CreatedById, x.ProjectId, x.Project.Code, x.Project.FamilyId, Customer = x.Project.Family.Title }).ToListAsync(ct);
        _acts.AddRange(returns.Select(x => new StaffAct(x.CreatedById, x.AtUtc, StaffActKind.Return)
        {
            SubjectId = x.Id, Board = x.Kind, FromId = x.FromId, From = x.FromTitle, To = x.ToTitle, Name = x.IsCorrection ? "اصلاح" : null, Text = string.IsNullOrWhiteSpace(x.Reason) ? null : $"علت: {x.Reason}",
            Backward = true, ProjectId = x.ProjectId, ProjectCode = x.Code, FamilyId = x.FamilyId, Customer = x.Customer
        }));

        var corrections = await db.Set<ProjectCorrection>().AsNoTracking().Where(x => x.DoneById != null && x.DoneAtUtc >= from && x.DoneAtUtc < to)
            .Select(x => new { x.Id, x.Work, At = x.DoneAtUtc.Value, UserId = x.DoneById.Value, x.ProjectReturn.ProjectId, x.ProjectReturn.Project.Code, x.ProjectReturn.Project.FamilyId, Customer = x.ProjectReturn.Project.Family.Title }).ToListAsync(ct);
        _acts.AddRange(corrections.Select(x => new StaffAct(x.UserId, x.At, StaffActKind.CorrectionDone)
        {
            SubjectId = x.Id, Board = Studio.Application.Features.ProjectReturns.ProjectWorkKinds.Board(x.Work), ProjectId = x.ProjectId, ProjectCode = x.Code, FamilyId = x.FamilyId, Customer = x.Customer
        }));

        await DoneAsync(ProductionTransitionKind.PhotoStage, db.Set<ProjectPhoto>().Where(x => x.DoneById != null && x.DoneAtUtc >= from && x.DoneAtUtc < to)
            .Select(x => new DoneRow { Id = x.Id, At = x.DoneAtUtc.Value, UserId = x.DoneById.Value, Time = x.ProjectTime, Project = x.ProjectTime.Project }), ct);
        await DoneAsync(ProductionTransitionKind.VideoStage, db.Set<ProjectVideo>().Where(x => x.DoneById != null && x.DoneAtUtc >= from && x.DoneAtUtc < to)
            .Select(x => new DoneRow { Id = x.Id, At = x.DoneAtUtc.Value, UserId = x.DoneById.Value, Time = x.ProjectTime, Project = x.ProjectTime.Project }), ct);
        await DoneAsync(ProductionTransitionKind.AlbumStage, db.Set<ProjectAlbum>().Where(x => x.DoneById != null && x.DoneAtUtc >= from && x.DoneAtUtc < to)
            .Select(x => new DoneRow { Id = x.Id, At = x.DoneAtUtc.Value, UserId = x.DoneById.Value, Time = x.ProjectTime, Project = x.ProjectTime.Project }), ct);
    }

    private sealed class DoneRow
    {
        public long Id { get; init; }
        public DateTime At { get; init; }
        public long UserId { get; init; }
        public ProjectTime Time { get; init; }
        public Project Project { get; init; }
    }

    private async Task DoneAsync(ProductionTransitionKind board, IQueryable<DoneRow> works, CancellationToken ct)
    {
        var rows = await works.AsNoTracking().Select(x => new { x.Id, x.At, x.UserId, x.Time.Date, ProjectId = x.Project.Id, x.Project.Code, x.Project.FamilyId, Customer = x.Project.Family.Title }).ToListAsync(ct);
        _acts.AddRange(rows.Select(x => new StaffAct(x.UserId, x.At, StaffActKind.Done)
        {
            SubjectId = x.Id, Board = board, Text = string.IsNullOrWhiteSpace(x.Date) ? null : $"تایم {x.Date}", ProjectId = x.ProjectId, ProjectCode = x.Code, FamilyId = x.FamilyId, Customer = x.Customer
        }));
    }

    #endregion

    #region Cheques and edits

    private static readonly Dictionary<string, string> ChequeFields = new()
    {
        ["amount"] = "مبلغ", ["ownerName"] = "صاحب چک", ["checkNumber"] = "شماره چک", ["bankName"] = "بانک", ["branchName"] = "شعبه", ["dueDate"] = "سررسید", ["description"] = "توضیحات"
    };

    private static string ChequeStatus(string stored) => stored switch
    {
        nameof(ChequeStatuses.Pending) => "در انتظار وصول", nameof(ChequeStatuses.Cleared) => "پاس‌شده",
        nameof(ChequeStatuses.Bounced) => "برگشت‌خورده", nameof(ChequeStatuses.Returned) => "عودت‌داده‌شده", _ => stored
    };

    private async Task ChequesAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromLocal, s.ToLocal);
        // The cheque of a «deleted» entry is hidden by the soft-delete filter.
        var rows = await db.Set<ChequeHistory>().AsNoTracking().IgnoreQueryFilters().Where(x => x.TenantId == db.CurrentTenantId && x.CreationTime >= from && x.CreationTime < to)
            .Select(x => new { x.Id, x.CreatedById, x.CreationTime, x.Action, x.Note, x.ChangesJson, x.Cheque.CheckNumber, x.Cheque.Amount, x.Cheque.FamilyId, Customer = x.Cheque.Family.Title, x.Cheque.ProjectId, Code = x.Cheque.Project.Code })
            .ToListAsync(ct);
        foreach (var x in rows)
        {
            var changes = ChequeRules.ReadChanges(x.ChangesJson);
            var status = changes.Find(c => c.Field == "status");
            var act = new StaffAct(x.CreatedById, Utc(x.CreationTime), x.Action switch
                { ChequeHistoryActions.Edit => StaffActKind.Edit, ChequeHistoryActions.Delete => StaffActKind.Delete, _ => StaffActKind.Cheque })
            {
                SubjectId = x.Id, Name = $"چک {x.CheckNumber}".Trim(), Text = x.Note, FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
            };
            _acts.Add(x.Action switch
            {
                ChequeHistoryActions.Create => act with { Name = $"چک {x.CheckNumber} را ثبت کرد", Amount = x.Amount },
                ChequeHistoryActions.StatusChange => act with { Name = $"وضعیت چک {x.CheckNumber} را تغییر داد", Text = Words(status is null ? null : $"از «{ChequeStatus(status.OldValue)}» به «{ChequeStatus(status.NewValue)}»", x.Note) },
                ChequeHistoryActions.Delete => act with { Changes = [new("مبلغ", null, null, x.Amount)] },
                _ => act with
                {
                    Changes = changes.Where(c => ChequeFields.ContainsKey(c.Field)).Select(c => c.Field == "amount"
                        ? new StaffChange(ChequeFields[c.Field], null, null, Number(c.OldValue), Number(c.NewValue)) : new StaffChange(ChequeFields[c.Field], c.OldValue, c.NewValue)).ToList()
                }
            });
        }
    }

    private static decimal? Number(string text) => decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null;

    private async Task EditsAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromUtc, s.ToUtc);
        var edits = await db.Set<StaffEdit>().AsNoTracking().Include(x => x.Fields).Where(x => x.AtUtc >= from && x.AtUtc < to).ToListAsync(ct);
        if (edits.Count == 0)
            return;
        // Deleted ones keep their names here.
        var (familyIds, projectIds) = (edits.Where(x => x.FamilyId != null).Select(x => x.FamilyId.Value).Distinct().ToList(), edits.Where(x => x.ProjectId != null).Select(x => x.ProjectId.Value).Distinct().ToList());
        var families = (await db.Set<Family>().AsNoTracking().IgnoreQueryFilters().Where(x => x.TenantId == db.CurrentTenantId && familyIds.Contains(x.Id)).Select(x => new { x.Id, x.Title, x.Deleted }).ToListAsync(ct)).ToDictionary(x => x.Id);
        var projects = (await db.Set<Project>().AsNoTracking().IgnoreQueryFilters().Where(x => x.TenantId == db.CurrentTenantId && projectIds.Contains(x.Id)).Select(x => new { x.Id, x.Code, x.Deleted }).ToListAsync(ct)).ToDictionary(x => x.Id);
        _acts.AddRange(edits.Select(x =>
        {
            var (family, project) = (families.GetValueOrDefault(x.FamilyId ?? 0), projects.GetValueOrDefault(x.ProjectId ?? 0));
            return new StaffAct(x.UserId, x.AtUtc, x.Kind == StaffEditKind.Delete ? StaffActKind.Delete : StaffActKind.Edit)
            {
                Subject = x.Subject, SubjectId = x.SubjectId, Name = x.Title, BySupport = x.BySupport, Customer = family?.Title, ProjectCode = project?.Code,
                // No link to what is gone.
                FamilyId = family is { Deleted: false } ? x.FamilyId : null, ProjectId = project is { Deleted: false } ? x.ProjectId : null,
                Changes = x.Fields.OrderBy(f => f.Id).Select(f => new StaffChange(f.Label, f.FromText, f.ToText, f.FromAmount, f.ToAmount)).ToList()
            };
        }));
    }

    #endregion

    #region The programme of the day

    /// <summary>Who had a session: the team of the day's project times, and photographers and videographers for the appointments of their shift.</summary>
    private async Task ProgrammeAsync(StaffDayScope s, CancellationToken ct)
    {
        // Text without a Gregorian column; old rows have no leading zeros.
        string[] stored = [s.Date, string.Join('/', s.Date.Split('/').Select(int.Parse))];
        var times = await db.Set<ProjectTime>().AsNoTracking()
            .Where(t => stored.Contains(t.Date) && t.StaffsActive && !t.Project.Deleted && !t.Project.IsFailed && (t.ScheduleId == null || !t.Schedule.IsCanceled))
            .SelectMany(t => t.Staffs, (t, p) => new { t.Id, t.Time, t.ScheduleId, t.ProjectId, t.Project.Code, t.Project.FamilyId, Customer = t.Project.Family.Title, Hall = t.Hall.Title, p.StaffUserRole.UserId, Role = p.StaffUserRole.Role.Title })
            .ToListAsync(ct);
        _acts.AddRange(times.GroupBy(x => (x.Id, x.UserId)).Select(g => g.First() is var x ? new StaffAct(x.UserId, At(s, x.Time), StaffActKind.Session)
        {
            SubjectId = x.Id, Name = string.Join("، ", g.Select(r => r.Role).Distinct()), Text = x.Hall, FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
        } : null));

        var day = DateOnly.FromDateTime(s.Day);
        var shifts = await db.Set<StudioWorkDay>().AsNoTracking().Where(d => !d.IsOff && d.MiladiDate == day)
            .SelectMany(d => d.Shifts, (d, x) => new { d.HallId, x.StartTime, x.EndTime, Staffs = x.Staffs.Where(p => DeskRoles.Contains(p.StaffUserRole.RoleId)).Select(p => p.StaffUserRole.UserId).ToList() })
            .ToListAsync(ct);
        shifts.RemoveAll(x => x.Staffs.Count == 0);
        if (shifts.Count == 0)
            return;
        var halls = shifts.Select(x => (long?)x.HallId).Distinct().ToList();
        var (from, to) = (s.Day.Date, s.Day.Date.AddDays(1));
        var appointments = await db.Set<Schedule>().AsNoTracking()
            .Where(x => !x.IsCanceled && halls.Contains(x.HallId) && x.Time != null && x.MiladiDate >= from && x.MiladiDate < to && (x.ProjectId == null || !x.Project.Deleted && !x.Project.IsFailed))
            .Select(x => new { x.Id, x.HallId, Start = x.Time.Value, x.Duration, Type = x.PhotoTopic.Title, Hall = x.Hall.Title, x.FamilyId, Customer = x.Family.Title, x.ProjectId, Code = x.Project.Code }).ToListAsync(ct);
        foreach (var (userId, x) in appointments.SelectMany(x => shifts.Where(h => h.HallId == x.HallId && GetMyDeskWeekQueryHandler.Overlaps(x.Start, x.Duration, h.StartTime, h.EndTime)).SelectMany(h => h.Staffs).Distinct().Select(u => (u, x))))
        {
            // Their own session of the appointment is there already; old sessions have no link to it.
            if (times.Exists(t => t.UserId == userId && (t.ScheduleId == x.Id || t.ScheduleId == null && t.ProjectId == x.ProjectId && t.Time == x.Start)))
                continue;
            _acts.Add(new StaffAct(userId, At(s, x.Start), StaffActKind.Session)
            {
                SubjectId = x.Id, Name = x.Type, Text = Words(x.Hall, "در شیفت"), FamilyId = x.FamilyId, Customer = x.Customer, ProjectId = x.ProjectId, ProjectCode = x.Code
            });
        }
    }

    private static DateTime At(StaffDayScope s, TimeSpan? time) => AlertTime.FromTehranWall(s.Day.Date + (time ?? TimeSpan.Zero));

    #endregion

    #region People and presence

    private async Task<List<StaffPerson>> PeopleAsync(CancellationToken ct)
    {
        var acted = _acts.Select(x => x.UserId).Distinct().ToList();
        // Somebody who left since still did that day's work.
        var people = await db.Set<User>().AsNoTracking().IgnoreQueryFilters().Where(x => x.TenantId == db.CurrentTenantId && (x.Active && !x.Deleted || acted.Contains(x.Id)))
            .Select(x => new
            {
                x.Id, x.FirstName, x.LastName, Active = x.Active && !x.Deleted,
                Roles = x.UserRoles.Where(r => !r.Deleted && r.Active).OrderBy(r => r.RoleId).Select(r => new { r.RoleId, r.Role.Title }).ToList()
            }).ToListAsync(ct);
        return people.Where(x => x.Roles.Count > 0 || acted.Contains(x.Id))
            .Select(x => new StaffPerson(x.Id, $"{x.FirstName} {x.LastName}".Trim(), x.Active, x.Roles.Select(r => new StaffRoleFact(r.RoleId, r.Title)).DistinctBy(r => r.Id).ToList())).ToList();
    }

    private async Task<Dictionary<long, StaffPresence>> PresenceAsync(StaffDayScope s, CancellationToken ct)
    {
        var (from, to) = (s.FromUtc, s.ToUtc);
        // Support signed in as somebody is not that person's presence: it is not in the sign-in log, and left out of the sessions.
        var signIns = await db.Set<LoginAuditLog>().AsNoTracking()
            .Where(x => x.Outcome == LoginOutcomes.Succeeded && x.EventType == null && x.UserId != null && x.OccurredAtUtc < to)
            .GroupBy(x => x.UserId.Value)
            .Select(g => new { UserId = g.Key, First = g.Min(x => x.OccurredAtUtc >= from ? (DateTime?)x.OccurredAtUtc : null), Last = g.Max(x => x.OccurredAtUtc) }).ToListAsync(ct);
        var open = (await db.Set<UserSession>().AsNoTracking()
            .Where(x => x.ImpersonatorUserName == null && x.CreatedUtc < from && x.LastSeenUtc >= from && (x.RevokedUtc == null || x.RevokedUtc >= from))
            .GroupBy(x => x.UserId).Select(g => new { UserId = g.Key, Since = g.Max(x => x.CreatedUtc), Seen = g.Any(x => x.LastSeenUtc < to) }).ToListAsync(ct)).ToDictionary(x => x.UserId);
        var presence = signIns.ToDictionary(x => x.UserId, x => new StaffPresence(x.First, open.GetValueOrDefault(x.UserId)?.Since, open.GetValueOrDefault(x.UserId)?.Seen == true, x.Last));
        foreach (var (userId, session) in open)
            presence.TryAdd(userId, new StaffPresence(null, session.Since, session.Seen, session.Since));
        return presence;
    }

    #endregion
}
