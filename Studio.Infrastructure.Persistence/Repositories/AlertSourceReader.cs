using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="IAlertSourceReader"/>
/// <remarks>
/// Every query is set-based (no per-row queries) and tenant-filtered by the context scope the caller selected with
/// <c>UseTenant</c>. Source decisions, all deliberate:
/// <list type="bullet">
/// <item><b>Debt</b> = positive net balance from <see cref="CustomerBalanceReader"/> (the canonical customer-balance rule).</item>
/// <item><b>Qualifying project</b> for debt age = the family's most recent project that is not deleted and not marked failed
/// (<c>IsFailed</c> = cancelled/unsuccessful); a record without a usable creation time is ignored.</item>
/// <item><b>Status entry time</b> = the latest <see cref="ProductionTransition"/> into the current status. Projects without one
/// (created before the history existed) are unknown and skipped — never dated by another column.</item>
/// <item><b>Correction</b> = an open <see cref="ProjectCorrection"/>; its clock starts when the project was sent back, its owner is the
/// designer or editor named for the work, or all of them.</item>
/// <item><b>Track</b> clock = its latest detail row (next action date/time, owner = next-action user); date-only values mean
/// "end of that day".</item>
/// <item><b>Schedule</b> start/deposit: Tehran wall-clock start; deposit paid = a non-voided <c>ScheduleDeposit</c> receipt linked
/// to the booking; the grace is measured from the booking's registration.</item>
/// </list>
/// </remarks>
public sealed class AlertSourceReader(StudioDbContext db, IStudioUnitOfWork uow, ILogger<AlertSourceReader> logger) : IAlertSourceReader
{
    private static readonly DateTime MinValidCreation = new(2000, 1, 1);

    public async Task<IReadOnlyDictionary<string, AlertFactResult>> ReadAsync(
        IReadOnlyCollection<string> conditions, DateTime nowUtc, CancellationToken ct)
    {
        var result = new Dictionary<string, AlertFactResult>();

        async Task Load(string group, string[] keys, Func<HashSet<string>, Task<Dictionary<string, List<AlertFact>>>> load)
        {
            var wanted = keys.Where(conditions.Contains).ToHashSet();
            if (wanted.Count == 0)
                return;
            try
            {
                var data = await load(wanted);
                foreach (var key in wanted)
                    result[key] = AlertFactResult.Ok(data.TryGetValue(key, out var facts) ? facts : []);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Unknown, not "nothing found": the reconciler leaves these conditions' alerts untouched.
                logger.LogError(ex, "Alert source group {Group} could not be read", group);
                foreach (var key in wanted)
                    result[key] = AlertFactResult.Unknown;
            }
        }

        await Load("finance", ["finance_debt_amount", "finance_debt_last_project"], w => ReadFinanceAsync(w, ct));
        await Load("project", ["project_stalled", "project_ready"], w => ReadProjectStatusAsync(w, ct));
        await Load("correction", ["project_correction"], _ => ReadCorrectionsAsync(ct));
        // Delivery dates, teams, the «ready» step and cheques: each its own group, so one that fails leaves the others readable.
        var production = new AlertProductionReader(db, uow);
        await Load("delivery", ["photo_due", "photo_overdue", "video_due", "video_overdue", "album_due", "album_overdue"], w => production.DeliveriesAsync(w, ct));
        await Load("no delivery date", ["project_no_due"], _ => production.NoDeliveryDateAsync(ct));
        await Load("team", ["project_no_team"], _ => production.TeamsAsync(nowUtc, ct));
        await Load("ready step", ["project_ready_step"], _ => production.ReadyStepsAsync(ct));
        await Load("cheque", ["finance_cheque_due", "finance_cheque_overdue", "finance_cheque_bounced"], w => production.ChequesAsync(w, ct));
        await Load("track", ["track_overdue", "track_due", "track_inactive", "track_no_owner", "track_no_next"], w => ReadTracksAsync(w, ct));
        await Load("schedule", ["schedule_due", "schedule_no_deposit"], w => ReadSchedulesAsync(w, nowUtc, ct));
        await Load("site", ["site_request_unreviewed"], w => ReadSiteRequestsAsync(w, ct));
        return result;
    }

    private async Task<Dictionary<string, List<AlertFact>>> ReadFinanceAsync(HashSet<string> wanted, CancellationToken ct)
    {
        var data = new Dictionary<string, List<AlertFact>>();
        var debtors = CustomerBalanceReader.Query(uow, new CustomerBalanceCriteria { Status = "debtor" });
        var rows = await debtors.Select(x => new { x.FamilyId, x.Net, x.Title }).ToListAsync(ct);
        if (rows.Count == 0)
            return data;

        if (wanted.Contains("finance_debt_amount"))
            data["finance_debt_amount"] = rows.Select(r => new AlertFact
            {
                Condition = "finance_debt_amount", SourceKind = AlertSourceKind.Family, EntityId = r.FamilyId, SourceId = r.FamilyId,
                FamilyId = r.FamilyId, Customer = r.Title, Amount = r.Net,
            }).ToList();

        if (wanted.Contains("finance_debt_last_project"))
        {
            var projects = await (from b in debtors
                                  join p in uow.Projects.AsNoTracking() on b.FamilyId equals p.FamilyId
                                  where !p.IsFailed && p.CreationTime > MinValidCreation
                                  select new { p.FamilyId, p.Id, p.CreationTime }).ToListAsync(ct);
            var latest = projects.GroupBy(p => p.FamilyId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(p => p.CreationTime).ThenByDescending(p => p.Id).First());
            // A family without a qualifying project is excluded from this condition (it can still match the amount-only rule).
            data["finance_debt_last_project"] = rows.Where(r => latest.ContainsKey(r.FamilyId)).Select(r => new AlertFact
            {
                Condition = "finance_debt_last_project", SourceKind = AlertSourceKind.Family, EntityId = r.FamilyId, SourceId = r.FamilyId,
                // The latest project id is the occurrence: a newer project starts a new occurrence (resets the age).
                Occurrence = latest[r.FamilyId].Id.ToString(), FamilyId = r.FamilyId, Customer = r.Title, Amount = r.Net,
                ReferenceUtc = AlertTime.FromServerLocal(latest[r.FamilyId].CreationTime),
            }).ToList();
        }
        return data;
    }

    private async Task<Dictionary<string, List<AlertFact>>> ReadProjectStatusAsync(HashSet<string> wanted, CancellationToken ct)
    {
        var transitions = db.Set<ProductionTransition>().AsNoTracking();
        var rows = await db.Set<Project>().AsNoTracking()
            .Where(p => !p.IsFailed && p.Status.StepKey != ProjectStatuses.SuccessFinished && p.Status.StepKey != ProjectStatuses.FailedFinished)
            .Select(p => new
            {
                p.Id, p.StatusId, p.FamilyId, FamilyTitle = p.Family.Title, StatusTitle = p.Status.Title,
                EnteredAt = transitions
                    .Where(t => t.ProjectId == p.Id && t.Kind == ProductionTransitionKind.ProjectStatus && t.ToId == p.StatusId)
                    .Max(t => (DateTime?)t.EnteredAtUtc),
            })
            .Where(x => x.EnteredAt != null) // unknown entry time: skipped, never substituted
            .ToListAsync(ct);

        var data = new Dictionary<string, List<AlertFact>>();
        if (rows.Count == 0)
            return data;

        var ids = rows.Select(r => r.Id).ToList();
        var types = (await db.Set<ProjectProjectType>().AsNoTracking().Where(x => ids.Contains(x.ProjectId))
                .Select(x => new { x.ProjectId, x.ProjectTypeId }).ToListAsync(ct))
            .ToLookup(x => x.ProjectId, x => x.ProjectTypeId);

        foreach (var condition in wanted)
            data[condition] = rows.Select(r => new AlertFact
            {
                Condition = condition, SourceKind = AlertSourceKind.Project, EntityId = r.Id, SourceId = r.Id,
                Occurrence = $"{r.StatusId}:{r.EnteredAt!.Value.Ticks}", FamilyId = r.FamilyId, Customer = r.FamilyTitle,
                StatusId = r.StatusId, ProjectTypeIds = types[r.Id].ToArray(), ReferenceUtc = DateTime.SpecifyKind(r.EnteredAt.Value, DateTimeKind.Utc),
                Context = $"وضعیت: {r.StatusTitle}",
            }).ToList();
        return data;
    }

    private async Task<Dictionary<string, List<AlertFact>>> ReadCorrectionsAsync(CancellationToken ct)
    {
        var rows = await db.Set<ProjectCorrection>().AsNoTracking()
            .Where(x => x.DoneAtUtc == null && !x.ProjectReturn.Project.IsFailed && x.ProjectReturn.Project.Family != null)
            .Select(x => new
            {
                x.Id, x.Work, x.ProjectReturn.AtUtc, x.ProjectReturn.Reason, x.ProjectReturn.ProjectId, x.ProjectReturn.Project.Code,
                x.ProjectReturn.Project.StatusId, x.ProjectReturn.Project.FamilyId, Family = x.ProjectReturn.Project.Family.Title,
                Types = x.ProjectReturn.Project.ProjectProjectTypes.Select(t => t.ProjectTypeId).ToList(),
            }).ToListAsync(ct);
        var ids = rows.Select(x => x.ProjectId).Distinct().ToList();
        var people = new Dictionary<ProjectWorkKind, ILookup<long, long>>();
        foreach (var work in rows.Select(x => x.Work).Distinct())
            people[work] = (await ProjectWorks.All(uow, ProjectWorkKinds.Category(work)).Where(x => ids.Contains(x.ProjectId) && x.WorkerId != null)
                .Select(x => new { x.ProjectId, x.WorkerId }).Distinct().ToListAsync(ct)).ToLookup(x => x.ProjectId, x => x.WorkerId.Value);
        var userIds = people.Values.SelectMany(x => x).SelectMany(x => x).Distinct().ToList();
        var names = await db.Set<User>().AsNoTracking().Where(x => userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.FirstName + " " + x.LastName, ct);

        return new Dictionary<string, List<AlertFact>>
        {
            ["project_correction"] = rows.Select(x =>
            {
                var workers = people[x.Work][x.ProjectId].ToList();
                return new AlertFact
                {
                    Condition = "project_correction", SourceKind = AlertSourceKind.Project, EntityId = x.ProjectId, SourceId = x.Id,
                    FamilyId = x.FamilyId, Customer = x.Family, StatusId = x.StatusId, ProjectTypeIds = x.Types,
                    ReferenceUtc = DateTime.SpecifyKind(x.AtUtc, DateTimeKind.Utc), OwnerId = workers.Count == 1 ? workers[0] : null,
                    OwnerIds = workers.Count > 1 ? workers : [],
                    OwnerName = workers.Count == 0 ? null : string.Join("، ", workers.Select(w => names.GetValueOrDefault(w)).Where(n => n != null)),
                    Context = $"اصلاحیه {ProjectWorkKinds.Title(x.Work)} پروژه {x.Code}: {(x.Reason.Length > 200 ? x.Reason[..200] + "…" : x.Reason)}",
                };
            }).ToList()
        };
    }

    private async Task<Dictionary<string, List<AlertFact>>> ReadTracksAsync(HashSet<string> wanted, CancellationToken ct)
    {
        var rows = await db.Set<Track>().AsNoTracking().Where(t => !t.IsCaseClosed)
            .Select(t => new TrackRow
            {
                Id = t.Id, FamilyId = t.FamilyId, FamilyTitle = t.Family.Title, TypeId = t.TypeId, TypeTitle = t.Type.Title,
                CreationTime = t.CreationTime,
                Last = t.Details.OrderByDescending(d => d.Id).Select(d => new TrackLast
                {
                    MiladiDate = d.MiladiDate, Time = d.Time, NextMiladiDate = d.NextMiladiDate, NextTime = d.NextTime,
                    NextTrackById = d.NextTrackById, NextName = d.NextTrackBy.FirstName + " " + d.NextTrackBy.LastName,
                }).FirstOrDefault(),
            }).ToListAsync(ct);

        AlertFact Make(string condition, TrackRow r, DateTime? reference) => new()
        {
            Condition = condition, SourceKind = AlertSourceKind.Track, EntityId = r.Id, SourceId = r.Id, FamilyId = r.FamilyId,
            Customer = r.FamilyTitle, TrackTypeId = r.TypeId, OwnerId = r.Last?.NextTrackById, OwnerName = r.Last?.NextTrackById == null ? null : r.Last.NextName,
            ReferenceUtc = reference, Context = $"نوع پیگیری: {r.TypeTitle}",
        };

        var data = new Dictionary<string, List<AlertFact>>();
        foreach (var condition in wanted)
        {
            var list = new List<AlertFact>();
            foreach (var r in rows)
            {
                switch (condition)
                {
                    case "track_overdue":
                    case "track_due":
                        if (r.Last?.NextMiladiDate is { } next)
                            list.Add(Make(condition, r, AlertTime.FromTehranWall(next, r.Last.NextTime)));
                        break;
                    case "track_no_next":
                        if (r.Last?.NextMiladiDate is null)
                            list.Add(Make(condition, r, null));
                        break;
                    case "track_no_owner":
                        if (r.Last?.NextTrackById is null)
                            list.Add(Make(condition, r, null));
                        break;
                    case "track_inactive":
                        if (r.Last != null)
                            list.Add(Make(condition, r, AlertTime.FromTehranWall(r.Last.MiladiDate, r.Last.Time)));
                        else if (r.CreationTime > MinValidCreation)
                            list.Add(Make(condition, r, AlertTime.FromServerLocal(r.CreationTime)));
                        break;
                }
            }
            data[condition] = list;
        }
        return data;
    }

    private async Task<Dictionary<string, List<AlertFact>>> ReadSchedulesAsync(HashSet<string> wanted, DateTime nowUtc, CancellationToken ct)
    {
        var today = AlertTime.ToTehran(nowUtc).Date;
        var receipts = db.Set<Transaction>().AsNoTracking();
        var rows = await db.Set<Schedule>().AsNoTracking()
            .Where(s => !s.IsCanceled && s.MiladiDate >= today.AddDays(-1))
            .Select(s => new ScheduleRow
            {
                Id = s.Id, FamilyId = s.FamilyId, FamilyTitle = s.Family.Title, MiladiDate = s.MiladiDate, Time = s.Time,
                CreationTime = s.CreationTime, RequiredGetDeposit = s.RequiredGetDeposit,
                // A website booking waiting for its receipt check or for the gateway is not «forgotten»: it has its own alert.
                SiteRequestWaiting = db.Set<BookingRequest>().Any(b => b.ScheduleId == s.Id
                    && (b.Status == BookingRequestStatus.PendingReview || b.Status == BookingRequestStatus.AwaitingPayment)),
                DepositPaid = receipts.Any(t => t.ScheduleId == s.Id && t.PayRegard == PayRegards.ScheduleDeposit
                                                && !t.IsVoided && t.VoidOfTransactionId == null && t.BesPrice > 0),
            }).ToListAsync(ct);

        var data = new Dictionary<string, List<AlertFact>>();
        AlertFact Make(string condition, ScheduleRow r, DateTime? reference) => new()
        {
            Condition = condition, SourceKind = AlertSourceKind.Schedule, EntityId = r.Id, SourceId = r.Id, FamilyId = r.FamilyId,
            Customer = r.FamilyTitle, ReferenceUtc = reference,
        };

        if (wanted.Contains("schedule_due"))
            data["schedule_due"] = rows.Where(r => r.Time != null)
                .Select(r => (Row: r, Start: AlertTime.FromTehranWall(r.MiladiDate.Date + r.Time!.Value)))
                .Where(x => x.Start > nowUtc)
                .Select(x => Make("schedule_due", x.Row, x.Start)).ToList();

        if (wanted.Contains("schedule_no_deposit"))
            // Active booking, deposit required and none received yet; grace counts from the booking's registration.
            data["schedule_no_deposit"] = rows
                .Where(r => r.RequiredGetDeposit && !r.DepositPaid && !r.SiteRequestWaiting && r.CreationTime > MinValidCreation
                            && (r.Time is null ? r.MiladiDate.Date >= today : AlertTime.FromTehranWall(r.MiladiDate.Date + r.Time.Value) > nowUtc))
                .Select(r => Make("schedule_no_deposit", r, AlertTime.FromServerLocal(r.CreationTime))).ToList();
        return data;
    }

    private sealed class TrackLast
    {
        public DateTime MiladiDate { get; set; }
        public string Time { get; set; }
        public DateTime? NextMiladiDate { get; set; }
        public string NextTime { get; set; }
        public long? NextTrackById { get; set; }
        public string NextName { get; set; }
    }

    private sealed class TrackRow
    {
        public long Id { get; set; }
        public long FamilyId { get; set; }
        public string FamilyTitle { get; set; }
        public long TypeId { get; set; }
        public string TypeTitle { get; set; }
        public DateTime CreationTime { get; set; }
        public TrackLast Last { get; set; }
    }

    /// <summary>Website requests nobody has dealt with: a receipt to check, or a payment for a time that was taken meanwhile.</summary>
    private async Task<Dictionary<string, List<AlertFact>>> ReadSiteRequestsAsync(HashSet<string> wanted, CancellationToken ct)
    {
        var rows = await (from r in db.Set<BookingRequest>().AsNoTracking()
                          where (r.Status == BookingRequestStatus.PendingReview || r.Status == BookingRequestStatus.NeedsReschedule)
                                && r.ScheduleId != null && r.SubmittedUtc != null
                          select new
                          {
                              r.Id, ScheduleId = r.ScheduleId.Value, r.FamilyId, r.SubmittedUtc, r.Status, r.PaymentMethod,
                              Family = db.Set<Family>().Where(f => f.Id == r.FamilyId).Select(f => f.Title).FirstOrDefault()
                          }).ToListAsync(ct);
        return new Dictionary<string, List<AlertFact>>
        {
            ["site_request_unreviewed"] = rows.Select(r => new AlertFact
            {
                Condition = "site_request_unreviewed", SourceKind = AlertSourceKind.Schedule, EntityId = r.ScheduleId, SourceId = r.Id,
                FamilyId = r.FamilyId, Customer = r.Family, ReferenceUtc = r.SubmittedUtc,
                Context = r.Status == BookingRequestStatus.NeedsReschedule ? "پرداخت شده؛ زمان انتخابی دیگر آزاد نبود" : "رسید منتظر بررسی"
            }).ToList()
        };
    }

    private sealed class ScheduleRow
    {
        public long Id { get; set; }
        public long FamilyId { get; set; }
        public string FamilyTitle { get; set; }
        public DateTime MiladiDate { get; set; }
        public TimeSpan? Time { get; set; }
        public DateTime CreationTime { get; set; }
        public bool SiteRequestWaiting { get; set; }
        public bool RequiredGetDeposit { get; set; }
        public bool DepositPaid { get; set; }
    }
}
