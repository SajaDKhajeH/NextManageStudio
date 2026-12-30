using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Alerts.Commands;
using Studio.Application.Features.Alerts.Notifications;
using Studio.Application.Features.Alerts.Queries;
using Studio.Application.Common;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Alert Center V2 end to end against a real SQL Server: migration, EF translation of the store/reader queries, evaluation
/// (create / idempotent repeat / resolve / cancel), per-user actions and the filtered unique index. Opt-in: runs only when
/// <c>STUDIO_INTEGRATION_DB</c> holds a connection string whose login may create databases; it creates and drops its own
/// throw-away database (the database named in the string is ignored).
/// </summary>
public class AlertCenterIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int TenantId = 1;

    private sealed class NoSignal : IAlertEvaluationSignal { public void MarkDirty(int tenantId) { } }

    private sealed class Tenancy : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = TenantId };
    }

    private sealed class Staff(Roles role, long userId, long userRoleId = 1) : ICurrentUserService
    {
        public long UserId => userId;
        public long UserRoleId => userRoleId;
        public Roles Role => role;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("مدیر تست");
    }

    private sealed class Ctx(string connection, ICurrentUserService user) : IAsyncDisposable
    {
        public StudioDbContext Db { get; } = new(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection).Options, user, new Tenancy());
        public StudioUnitOfWork Uow => new(Db, NullLogger<StudioUnitOfWork>.Instance);
        public AlertStore Store => new(Db);
        public AlertAccess Access => new(Uow, user);
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    [Fact]
    public async Task Rules_evaluation_and_actions_against_a_real_database()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var name = "StudioAlerts_" + Guid.NewGuid().ToString("N")[..8];
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
        var admin = new Staff(Roles.Admin, 1);

        await using var setup = new Ctx(connection, admin);
        try
        {
            await setup.Db.Database.MigrateAsync();
            var seeded = await Seed(setup.Db);

            // ---- the pages exist for the permission screen
            Assert.Contains(await setup.Db.Set<Studio.Domain.Entities.Permissions.Page>().Select(x => x.Name).ToListAsync(), n => n == "AlertCenter.aspx");

            // ---- settings + rules through the real handlers (as an admin)
            await using (var c = new Ctx(connection, admin))
            {
                var settings = await new SaveSettingsCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(new SaveSettingsCommand
                {
                    Enabled = true, DigestTime = "09:00",
                    CategoryEnabled = Enum.GetValues<AlertCategory>().ToDictionary(AlertCatalog.CategoryName, _ => true),
                }, default);
                Assert.True(settings.Success, settings.Message);
                // The ready-made rules came with the settings; this test brings its own (they have a test of their own).
                c.Db.UseTenant(TenantId);
                await c.Db.Set<AlertRule>().Where(x => x.Condition != "project_correction").ExecuteUpdateAsync(s => s.SetProperty(x => x.Enabled, false));
                c.Db.ChangeTracker.Clear();

                async Task<AlertRuleDto> Save(AlertRuleDto dto)
                {
                    var r = await new SaveRuleCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal())
                        .Handle(Map(dto), default);
                    Assert.True(r.Success, r.Message);
                    return r.Data;
                }
                var debt = await Save(Rule("finance_debt_last_project", "finance", hours: 240, amount: 500000));
                await Save(Rule("finance_debt_amount", "finance", hours: 0, amount: 100));
                var stalled = await Save(Rule("project_stalled", "project", hours: 120, statuses: [seeded.StatusId]));
                await Save(Rule("track_overdue", "track", hours: 0));
                await Save(Rule("schedule_no_deposit", "schedule", hours: 24));
                // W5-04: read from the real tables (no website request exists here, so it yields nothing but must be readable).
                await Save(Rule("site_request_unreviewed", "schedule", hours: 2));
                Assert.False(string.IsNullOrEmpty(debt.Version));

                // overlap of the same rank is refused; a stale version is refused (no lost update)
                var dup = await new SaveRuleCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal())
                    .Handle(Map(Rule("project_stalled", "project", hours: 48, statuses: [seeded.StatusId])), default);
                Assert.False(dup.Success);
                debt.Version = Convert.ToBase64String(new byte[8]);
                var stale = await new SaveRuleCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(Map(debt), default);
                Assert.False(stale.Success);
            }

            // ---- evaluation creates exactly the expected alerts; a second run creates nothing
            async Task<AlertRunSummary> Evaluate()
            {
                await using var c = new Ctx(connection, admin);
                return await new AlertEvaluationService(c.Uow, c.Store, new AlertSourceReader(c.Db, c.Uow, NullLogger<AlertSourceReader>.Instance),
                    NullLogger<AlertEvaluationService>.Instance).RunAsync(TenantId, DateTime.UtcNow, default);
            }
            var first = await Evaluate();
            var second = await Evaluate();
            Assert.Equal(0, first.UnreadableConditions);
            Assert.Equal(0, second.Created);

            await using (var c = new Ctx(connection, admin))
            {
                c.Db.UseTenant(TenantId);
                var active = await c.Db.Set<Alert>().AsNoTracking().Where(a => a.Status == AlertStatus.Active).ToListAsync();
                var byCondition = active.GroupBy(a => a.Condition).ToDictionary(g => g.Key, g => g.Count());
                Assert.Equal(1, byCondition.GetValueOrDefault("finance_debt_last_project")); // 11-day-old project, debt 900k
                Assert.Equal(2, byCondition.GetValueOrDefault("finance_debt_amount"));       // both indebted families
                Assert.Equal(1, byCondition.GetValueOrDefault("project_stalled"));           // entry time known (back-dated 6 days)
                Assert.Equal(1, byCondition.GetValueOrDefault("track_overdue"));
                Assert.Equal(1, byCondition.GetValueOrDefault("schedule_no_deposit"));
                Assert.False(byCondition.ContainsKey("project_ready"));
                // the rule comes with the settings; the return without an open correction calls nobody
                var correction = Assert.Single(active, a => a.Condition == "project_correction");
                Assert.Equal((seeded.ProjectId, "خانواده بدهکار"), (correction.EntityId, correction.CustomerName));
                Assert.Contains("اصلاحیه عکس پروژه A1: نور عکس ۳", correction.Detail);
                // the unknown-entry project (no transition) produced nothing

                // the interceptor recorded the status entry when the project was inserted
                Assert.True(await c.Db.Set<ProductionTransition>().AnyAsync(t => t.ProjectId == seeded.ProjectId && t.Kind == ProductionTransitionKind.ProjectStatus));
                Assert.All(active, a => Assert.True(DateTime.UtcNow - a.CreatedAtUtc < TimeSpan.FromMinutes(5)));
            }

            // ---- workspace, per-user actions
            await using (var c = new Ctx(connection, admin))
            {
                var ws = await new GetAlertWorkspaceQueryHandler(c.Uow, c.Store, c.Access, new Tenancy())
                    .Handle(new GetAlertWorkspaceQuery { Tab = "active", Category = "finance", PageSize = 10 }, default);
                Assert.True(ws.Success, ws.Message);
                Assert.Equal(3, ws.Data.TotalCount);
                Assert.Equal(7, ws.Data.Summary.ActiveCount);
                Assert.Equal(3, ws.Data.Summary.CategoryCounts["finance"]);
                Assert.All(ws.Data.Alerts, a => Assert.Equal(DateTimeKind.Utc, a.CreatedAt.Kind));
                Assert.Equal("ریال", ws.Data.Currency); // no IsToman setting in the throw-away tenant

                var target = ws.Data.Alerts[0];
                var actions = new AlertActionCommandHandler(c.Uow, c.Store, c.Access, admin);
                Assert.True((await actions.Handle(new AlertActionCommand { AlertId = target.Id, Action = "read" }, default)).Success);
                Assert.True((await actions.Handle(new AlertActionCommand { AlertId = target.Id, Action = "snooze", SnoozeHours = 2 }, default)).Success);
                Assert.True((await actions.Handle(new AlertActionCommand { AlertId = target.Id, Action = "accept" }, default)).Success);
                Assert.False((await actions.Handle(new AlertActionCommand { AlertId = target.Id, Action = "resolveDemo" }, default)).Success);

                var after = await new GetAlertWorkspaceQueryHandler(c.Uow, c.Store, c.Access, new Tenancy())
                    .Handle(new GetAlertWorkspaceQuery { Tab = "active", Category = "finance", Read = "read" }, default);
                var row = Assert.Single(after.Data.Alerts);
                Assert.Equal((target.Id, "مدیر تست", true), (row.Id, row.AcceptedBy, row.SnoozeUntil != null));
                Assert.Equal(AlertStatusName.Active, row.Status); // none of the personal acts resolved it

                var report = await new GetAlertWorkspaceQueryHandler(c.Uow, c.Store, c.Access, new Tenancy()).Handle(new GetAlertWorkspaceQuery { Tab = "reports" }, default);
                Assert.Equal(7, report.Data.Report.Groups.Sum(g => g.ActiveCount));
                var rules = await new GetAlertWorkspaceQueryHandler(c.Uow, c.Store, c.Access, new Tenancy()).Handle(new GetAlertWorkspaceQuery { Tab = "rules" }, default);
                Assert.Equal(7, rules.Data.Rules.Count(r => r.Enabled)); // the six of this test + project_correction
            }

            // ---- a secretary without the page permission sees nothing
            await using (var c = new Ctx(connection, new Staff(Roles.Secretary, 2, userRoleId: 999)))
            {
                var denied = await new GetAlertSummaryQueryHandler(c.Store, c.Access).Handle(new GetAlertSummaryQuery(), default);
                Assert.False(denied.Success);
            }

            // ---- payment clears the debt → debt alerts resolve; the rest stay
            await using (var c = new Ctx(connection, admin))
            {
                c.Db.UseTenant(TenantId);
                c.Db.Add(new Transaction
                {
                    TenantId = TenantId, CreatedById = 1, FamilyId = seeded.DebtorFamilyId, PayRegard = PayRegards.CustomerPay,
                    BedPrice = 0, BesPrice = 900000, Date = "1405/09/20", MiladiDate = DateTime.Today, PriceUnit = "IRT",
                });
                await c.Db.SaveChangesAsync();
            }
            var third = await Evaluate();
            Assert.True(third.Resolved >= 2);
            await using (var c = new Ctx(connection, admin))
            {
                c.Db.UseTenant(TenantId);
                var resolved = await c.Db.Set<Alert>().AsNoTracking().Where(a => a.Status == AlertStatus.Resolved).Select(a => a.Condition).ToListAsync();
                Assert.Contains("finance_debt_last_project", resolved);
            }

            // ---- switching the module off cancels (not resolves) and keeps the history
            await using (var c = new Ctx(connection, admin))
            {
                var off = await new SaveSettingsCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(new SaveSettingsCommand
                {
                    Enabled = false, DigestTime = "09:00",
                    CategoryEnabled = Enum.GetValues<AlertCategory>().ToDictionary(AlertCatalog.CategoryName, _ => true),
                }, default);
                Assert.True(off.Success, off.Message);
            }
            await using (var c = new Ctx(connection, admin))
            {
                c.Db.UseTenant(TenantId);
                Assert.Equal(0, await c.Db.Set<Alert>().CountAsync(a => a.Status == AlertStatus.Active));
                Assert.True(await c.Db.Set<Alert>().CountAsync(a => a.Status == AlertStatus.Cancelled) >= 4);
                Assert.True(await c.Db.Set<AlertEvent>().CountAsync(e => e.Type == AlertEventType.Cancelled) >= 4);
            }
        }
        finally
        {
            await setup.Db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class FakeSms : ISmsSender
    {
        public List<(string To, string Text)> Sent { get; } = [];
        public bool Fail { get; set; }
        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            if (Fail)
                return Task.FromResult(Result<SendSmsResult>.Failed("provider down"));
            Sent.Add((receiver, text));
            return Task.FromResult(Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = "1", Cost = 1 }));
        }
        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct) => SendSmsAsync(tenantId, receiver, text, ct);
    }

    [Fact]
    public async Task Sms_is_queued_deferred_in_quiet_hours_capped_and_sent_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var name = "StudioAlertSms_" + Guid.NewGuid().ToString("N")[..8];
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
        var admin = new Staff(Roles.Admin, 1);
        await using var setup = new Ctx(connection, admin);
        try
        {
            await setup.Db.Database.MigrateAsync();
            await Seed(setup.Db);

            // A real admin account with a mobile number (the recipient).
            var user = new User { TenantId = TenantId, CreatedById = 1, FirstName = "مدیر", LastName = "پیامک", Mobile = "09120000099", UserName = "sms-admin", Password = "x", Active = true, Gender = Gender.Male };
            setup.Db.Add(user);
            await setup.Db.SaveChangesAsync();
            setup.Db.Add(new UserRole { TenantId = TenantId, CreatedById = 1, UserId = user.Id, RoleId = (byte)Roles.Admin, Active = true });
            await setup.Db.SaveChangesAsync();

            await using (var c = new Ctx(connection, admin))
            {
                Assert.True((await new SaveSettingsCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(new SaveSettingsCommand
                {
                    Enabled = true, DigestTime = "09:00",
                    CategoryEnabled = Enum.GetValues<AlertCategory>().ToDictionary(AlertCatalog.CategoryName, _ => true),
                }, default)).Success);
                c.Db.UseTenant(TenantId);
                Assert.False(await c.Db.Set<AlertRule>().AnyAsync(x => x.Sms)); // no ready-made rule texts anybody
                var rule = Rule("finance_debt_amount", "finance", hours: 0, amount: 100);
                rule.Sms = true;
                Assert.True((await new SaveRuleCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(Map(rule), default)).Success);
                await c.Db.Set<AlertSettings>().ExecuteUpdateAsync(s => s.SetProperty(x => x.DailySmsCap, 1)); // cap of one per day
            }

            async Task<AlertRunSummary> Evaluate()
            {
                await using var c = new Ctx(connection, admin);
                return await new AlertEvaluationService(c.Uow, c.Store, new AlertSourceReader(c.Db, c.Uow, NullLogger<AlertSourceReader>.Instance),
                    NullLogger<AlertEvaluationService>.Instance).RunAsync(TenantId, DateTime.UtcNow, default);
            }
            Assert.Equal(2, (await Evaluate()).Queued);        // two indebted families → two initial rows for the one admin
            Assert.Equal(0, (await Evaluate()).Queued);        // a repeat queues nothing (idempotency keys)

            var sms = new FakeSms();
            async Task<AlertDeliverySummary> Deliver(DateTime now)
            {
                await using var c = new Ctx(connection, admin);
                return await new AlertSmsDeliveryService(c.Uow, c.Store, sms, NullLogger<AlertSmsDeliveryService>.Instance).RunAsync(TenantId, now, default);
            }

            // Next local day 03:00 Tehran (inside quiet hours): everything is deferred, nothing is sent.
            var tomorrow = AlertTime.ToTehran(DateTime.UtcNow).Date.AddDays(1);
            var quiet = await Deliver(AlertTime.FromTehranWall(tomorrow.AddHours(3)));
            Assert.Equal((0, 2), (quiet.Sent, quiet.Deferred));
            Assert.Empty(sms.Sent);

            // 09:00: the cap of one per user per day lets exactly one through; the other waits for the next day.
            var morning = AlertTime.FromTehranWall(tomorrow.AddHours(9));
            var first = await Deliver(morning);
            Assert.Equal((1, 1), (first.Sent, first.Deferred));
            var text = Assert.Single(sms.Sent);
            Assert.Equal("09120000099", text.To);
            Assert.DoesNotContain("بدهکار", text.Text); // no customer names or amounts in the text

            Assert.Equal(0, (await Deliver(morning.AddMinutes(1))).Sent); // same day: capped, and the sent row is never resent

            // A failing provider backs off instead of marking anything sent.
            sms.Fail = true;
            var nextDay = AlertTime.FromTehranWall(tomorrow.AddDays(1).AddHours(9));
            var failed = await Deliver(nextDay);
            Assert.Equal((0, 1), (failed.Sent, failed.Failed));
            sms.Fail = false;

            await using var check = new Ctx(connection, admin);
            check.Db.UseTenant(TenantId);
            var rows = await check.Db.Set<AlertOutbox>().AsNoTracking().ToListAsync();
            Assert.Equal(1, rows.Count(r => r.Status == AlertOutboxStatus.Sent));
            var pending = Assert.Single(rows, r => r.Status == AlertOutboxStatus.Pending);
            Assert.Equal(1, pending.AttemptCount);
            Assert.NotNull(pending.NextAttemptAtUtc);
        }
        finally
        {
            await setup.Db.Database.EnsureDeletedAsync();
        }
    }

    private static class AlertStatusName { public const string Active = "active"; }

    private static AlertRuleDto Rule(string condition, string category, int hours, long? amount = null, long[]? statuses = null) => new()
    {
        Title = "قانون " + condition, Condition = condition, Category = category, ThresholdHours = hours,
        MinDebtAmount = AlertCatalog.Find(condition)!.Money ? amount ?? 0 : null,
        StatusIds = (statuses ?? []).ToList(), Priority = "important", Recipients = ["Admin"], Enabled = true,
    };

    private static SaveRuleCommand Map(AlertRuleDto d) => new()
    {
        Id = d.Id, Title = d.Title, Condition = d.Condition, Category = d.Category, ThresholdHours = d.ThresholdHours,
        MinDebtAmount = d.MinDebtAmount, StageIds = d.StageIds, StatusIds = d.StatusIds, ProjectTypeIds = d.ProjectTypeIds,
        TrackTypeIds = d.TrackTypeIds, TrackStatusIds = d.TrackStatusIds, Priority = d.Priority, Recipients = d.Recipients,
        ReminderHours = d.ReminderHours, EscalateHours = d.EscalateHours, CriticalHours = d.CriticalHours, Sms = d.Sms,
        Enabled = d.Enabled, Version = d.Version,
    };

    private sealed record Seeded(long StatusId, long ProjectId, long DebtorFamilyId);

    private static async Task<Seeded> Seed(StudioDbContext db)
    {
        db.UseTenant(TenantId);
        Person P(string first, string mobile) => new() { TenantId = TenantId, CreatedById = 1, FirstName = first, LastName = "تست", Mobile = mobile, Gender = Gender.Male };
        var p1 = P("علی", "09120000001"); var p2 = P("رضا", "09120000002"); var p3 = P("حسن", "09120000003");
        db.AddRange(p1, p2, p3);
        await db.SaveChangesAsync();
        Family F(string title, Person father) => new() { TenantId = TenantId, CreatedById = 1, Title = title, Active = true, Address = "x", FatherId = father.Id };
        var debtor = F("خانواده بدهکار", p1); var small = F("خانواده کم‌بدهی", p2); var clean = F("خانواده تسویه", p3);
        db.AddRange(debtor, small, clean);
        await db.SaveChangesAsync();

        Transaction T(Family f, decimal bed) => new()
        {
            TenantId = TenantId, CreatedById = 1, FamilyId = f.Id, PayRegard = PayRegards.CustomerPay, BedPrice = bed, BesPrice = 0,
            Date = "1405/09/01", MiladiDate = DateTime.Today.AddDays(-20), PriceUnit = "IRT",
        };
        db.AddRange(T(debtor, 900000), T(small, 200000));
        await db.SaveChangesAsync();

        var status = new ProjectStatus { TenantId = TenantId, CreatedById = 1, Title = "ادیت", Description = "", Active = true, Priority = 1, Color = "#000", StepKey = ProjectStatuses.ReadyForWorking };
        db.Add(status);
        await db.SaveChangesAsync();

        // The debtor's latest project is 11 days old (server-local creation stamp, as the real interceptor writes it).
        Project Pr(Family f, string code, int ageDays) => new()
        {
            TenantId = TenantId, CreatedById = 1, CreationTime = DateTime.Now.AddDays(-ageDays), Title = "پروژه " + code, Code = code,
            FamilyId = f.Id, StatusId = status.Id,
        };
        var withHistory = Pr(debtor, "A1", 11);
        var unknownEntry = Pr(small, "B1", 30);
        db.AddRange(withHistory, unknownEntry);
        await db.SaveChangesAsync();

        ProjectReturn Back(Project project, string reason, params ProjectCorrection[] corrections) => new()
        {
            TenantId = TenantId, CreatedById = 1, ProjectId = project.Id, Kind = ProductionTransitionKind.PhotoStage, FromId = 3, ToId = 1, FromTitle = "ادیت", ToTitle = "انتخاب",
            Reason = reason, IsCorrection = corrections.Length > 0, AtUtc = DateTime.UtcNow.AddMinutes(-5), Corrections = corrections,
        };
        db.AddRange(Back(withHistory, "نور عکس ۳", new ProjectCorrection { TenantId = TenantId, CreatedById = 1, Work = ProjectWorkKind.Photo }), Back(unknownEntry, "تعویض طراح"));
        await db.SaveChangesAsync();

        // Back-date the recorded status entry of one project to 6 days ago; delete the other's so its entry time is unknown.
        await db.Set<ProductionTransition>().Where(t => t.ProjectId == withHistory.Id).ExecuteUpdateAsync(s => s.SetProperty(t => t.EnteredAtUtc, DateTime.UtcNow.AddDays(-6)));
        await db.Set<ProductionTransition>().Where(t => t.ProjectId == unknownEntry.Id).ExecuteDeleteAsync();

        var trackType = new Item("پیگیری") { TenantId = TenantId, CreatedById = 1, CategoryId = (short)Categories.TrackType, Active = true };
        var topic = new Item("عروسی") { TenantId = TenantId, CreatedById = 1, CategoryId = (short)Categories.ProjectType, Active = true };
        db.AddRange(trackType, topic);
        await db.SaveChangesAsync();

        var track = new Track { TenantId = TenantId, FamilyId = clean.Id, TypeId = trackType.Id, IsCaseClosed = false, CreatedById = 1, CreationTime = DateTime.Now.AddDays(-5) };
        db.Add(track);
        await db.SaveChangesAsync();
        db.Add(new TrackDetail
        {
            TenantId = TenantId, TrackId = track.Id, CreatedById = 1, Desc = "تماس", Date = "1405/09/10", MiladiDate = DateTime.Today.AddDays(-3), Time = "10:00",
            NextDate = "1405/09/12", NextMiladiDate = DateTime.Today.AddDays(-1), NextTime = "10:00",
        });

        db.Add(new Schedule
        {
            TenantId = TenantId, CreatedById = 1, CreationTime = DateTime.Now.AddDays(-2), FamilyId = clean.Id, Date = "1405/09/30",
            MiladiDate = DateTime.Today.AddDays(5), Time = TimeSpan.FromHours(10), EndTime = TimeSpan.FromHours(11), Duration = 60,
            PhotoTopicId = topic.Id, RequiredGetDeposit = true, Description = "",
        });
        await db.SaveChangesAsync();
        return new Seeded(status.Id, withHistory.Id, debtor.Id);
    }
}
