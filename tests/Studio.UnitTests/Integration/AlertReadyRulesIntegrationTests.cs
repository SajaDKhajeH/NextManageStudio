using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Alerts.Commands;
using Studio.Application.Features.Alerts.Queries;
using Studio.Application.Features.Permissions.Queries.GetMenus;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Shared.Extentions;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The ready-made rules of a studio from the first look to the alerts, with what the manager, the secretary, a designer and an
/// editor each see. Opt-in like <see cref="AlertCenterIntegrationTests"/>; creates and drops its own database.
/// </summary>
public class AlertReadyRulesIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int TenantId = 1;

    private sealed class NoSignal : IAlertEvaluationSignal { public void MarkDirty(int tenantId) { } }

    private sealed class Tenancy : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = TenantId };
    }

    private sealed class Staff(Roles role, long userId, long userRoleId = 0) : ICurrentUserService
    {
        public long UserId => userId;
        public long UserRoleId => userRoleId;
        public Roles Role => role;
        public bool IsStaffTeam => role is Roles.Admin or Roles.Secretary;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("کاربر تست");
    }

    private sealed class Ctx : IAsyncDisposable
    {
        private readonly ICurrentUserService _user;
        public Ctx(string connection, ICurrentUserService user)
        {
            _user = user;
            Db = new(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection).Options, user, new Tenancy());
            Db.UseTenant(TenantId);
        }
        public StudioDbContext Db { get; }
        public StudioUnitOfWork Uow => new(Db, NullLogger<StudioUnitOfWork>.Instance);
        public AlertStore Store => new(Db);
        public AlertAccess Access => new(Uow, _user);
        public async Task<AlertWorkspaceDto> Workspace(string tab)
        {
            var result = await new GetAlertWorkspaceQueryHandler(Uow, Store, Access, new Tenancy()).Handle(new GetAlertWorkspaceQuery { Tab = tab, PageSize = 100 }, default);
            Assert.True(result.Success, result.Message);
            return result.Data;
        }
        public async Task<List<string>> Menus()
            => (await new GetMenusHandler(Uow, _user, Store).Handle(new GetMenusQuery(), default)).Select(x => x.Name).ToList();
        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    [Fact]
    public async Task Ready_rules_from_the_first_look_to_what_each_role_sees()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var name = "StudioReadyAlerts_" + Guid.NewGuid().ToString("N")[..8];
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = name }.ConnectionString;
        var admin = new Staff(Roles.Admin, 1);
        await using var setup = new Ctx(connection, admin);
        try
        {
            await setup.Db.Database.MigrateAsync();
            var s = await Seed(setup.Db);
            var designer = new Staff(Roles.Designer, s.Designer);
            var editor = new Staff(Roles.Editor, s.Editor);

            async Task<AlertRunSummary> Evaluate()
            {
                await using var c = new Ctx(connection, admin);
                var run = await new AlertEvaluationService(c.Uow, c.Store, new AlertSourceReader(c.Db, c.Uow, NullLogger<AlertSourceReader>.Instance),
                    NullLogger<AlertEvaluationService>.Instance).RunAsync(TenantId, DateTime.UtcNow, default);
                Assert.Equal(0, run.UnreadableConditions);
                return run;
            }
            async Task Switch(bool on)
            {
                await using var c = new Ctx(connection, admin);
                var saved = await new SaveSettingsCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(new SaveSettingsCommand
                {
                    Enabled = on, DigestTime = "09:00", CategoryEnabled = Enum.GetValues<AlertCategory>().ToDictionary(AlertCatalog.CategoryName, _ => true),
                }, default);
                Assert.True(saved.Success, saved.Message);
            }
            async Task<ILookup<string, Alert>> Active()
            {
                await using var c = new Ctx(connection, admin);
                return (await c.Db.Set<Alert>().AsNoTracking().Where(a => a.Status == AlertStatus.Active).ToListAsync()).ToLookup(a => a.Condition);
            }

            // ---- the first look: 17 rules to read and change, nothing on, nobody called
            await using (var c = new Ctx(connection, admin))
            {
                var ws = await c.Workspace("rules");
                Assert.Equal(17, ws.Rules.Count);
                Assert.False(ws.Settings.Enabled);
                Assert.All(ws.Rules, r => Assert.False(r.Sms));
                Assert.Equal(17, (await c.Workspace("rules")).Rules.Count); // looking again adds nothing
            }
            Assert.Equal(0, (await Evaluate()).Created);
            await using (var c = new Ctx(connection, designer))
                Assert.DoesNotContain("AlertCenter.aspx", await c.Menus());

            // ---- the manager switches it on
            await Switch(true);
            await Evaluate();
            Assert.Equal(0, (await Evaluate()).Created);
            var active = await Active();
            var near = Assert.Single(active["photo_due"]);
            Assert.Equal((s.Project, s.Designer, "مریم طراح"), (near.EntityId, near.OwnerUserId, near.OwnerName));
            Assert.Contains("عکس‌های تایم باغ", near.Detail);
            Assert.Contains("2 روز تا تحویل مانده است", near.Detail);
            var late = Assert.Single(active["video_overdue"]); // the finished film and the board's last step call nobody
            Assert.Equal(s.Editor, late.OwnerUserId);
            Assert.Contains("3 روز از تحویل گذشته است", late.Detail);
            Assert.Equal(AlertPriority.Important, late.Priority);
            Assert.Empty(active["photo_overdue"]);
            Assert.Contains("تاریخ تحویل آلبوم برای", Assert.Single(active["project_no_due"]).Detail);
            Assert.Empty(active["project_no_team"]);     // waits for the project types
            Assert.Empty(active["project_ready_step"]);  // waits for the step
            Assert.Single(active["finance_cheque_due"]);
            Assert.Single(active["finance_cheque_overdue"]);
            Assert.Contains("3,000,000", Assert.Single(active["finance_cheque_bounced"]).Detail.Replace('٬', ',').Replace('،', ','));
            var correction = Assert.Single(active["project_correction"]);
            Assert.Null(correction.OwnerUserId);

            // ---- who sees what
            await using (var c = new Ctx(connection, designer))
            {
                var ws = await c.Workspace("active");
                Assert.Equal(["photo_due", "project_correction"], ws.Alerts.Select(a => a.Condition).OrderBy(x => x));
                Assert.Equal((2, false), (ws.Summary.ActiveCount, ws.CanManage));
                Assert.Empty((await c.Workspace("rules")).Rules);
                Assert.Contains("AlertCenter.aspx", await c.Menus());
                var foreign = await new AlertActionCommandHandler(c.Uow, c.Store, c.Access, designer).Handle(new AlertActionCommand { AlertId = late.Id, Action = "read" }, default);
                Assert.False(foreign.Success);
                var own = await new AlertActionCommandHandler(c.Uow, c.Store, c.Access, designer).Handle(new AlertActionCommand { AlertId = near.Id, Action = "accept" }, default);
                Assert.True(own.Success, own.Message);
                Assert.False((await new SaveSettingsCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(new SaveSettingsCommand(), default)).Success);
                var profile = new PersonnelProfileReader(c.Db);
                Assert.Equal(2, (await profile.GetOwnedAlertsAsync(s.Designer, false, true, default)).Count);
            }
            await using (var c = new Ctx(connection, new Staff(Roles.Designer, s.SecondDesigner)))
                Assert.Equal(["project_correction"], (await c.Workspace("active")).Alerts.Select(a => a.Condition));
            await using (var c = new Ctx(connection, editor))
                Assert.Equal(["video_overdue"], (await c.Workspace("active")).Alerts.Select(a => a.Condition));
            await using (var c = new Ctx(connection, new Staff(Roles.Secretary, 90, s.SecretaryRole)))
            {
                var seen = (await c.Workspace("active")).Alerts;
                Assert.DoesNotContain(seen, a => a.Category == "finance");
                Assert.Equal(4, seen.Count);
            }
            await using (var c = new Ctx(connection, new Staff(Roles.Photographer, s.Designer)))
                Assert.Null(await c.Access.GetViewerAsync(default));

            // ---- the two rules that need a choice
            async Task<Application.Common.Result<AlertRuleDto>> Choose(string condition, Action<SaveRuleCommand> edit)
            {
                await using var c = new Ctx(connection, admin);
                var r = (await c.Workspace("rules")).Rules.Single(x => x.Condition == condition);
                var command = new SaveRuleCommand
                {
                    Id = r.Id, Title = r.Title, Condition = r.Condition, Category = r.Category, ThresholdHours = r.ThresholdHours, Priority = r.Priority,
                    Recipients = r.Recipients, Enabled = true, Version = r.Version, StageIds = r.StageIds, ProjectTypeIds = r.ProjectTypeIds
                };
                edit(command);
                return await new SaveRuleCommandHandler(c.Uow, c.Store, c.Access, new Tenancy(), new NoSignal()).Handle(command, default);
            }
            Assert.False((await Choose("project_no_team", _ => { })).Success);
            Assert.False((await Choose("project_ready_step", _ => { })).Success);
            Assert.True((await Choose("project_no_team", r => r.ProjectTypeIds = [s.Wedding])).Success);
            Assert.True((await Choose("project_ready_step", r => r.StageIds = [s.ReadyStep])).Success);
            await Evaluate();
            active = await Active();
            var team = Assert.Single(active["project_no_team"]); // the birthday and the wedding with one person call nobody
            Assert.Equal(s.Wedding1, team.EntityId);
            Assert.Contains("کسی در تیم اجرایی نیست", team.Detail);
            Assert.Contains("تایم فردا است", team.Detail);
            Assert.Equal(s.Finished, Assert.Single(active["project_ready_step"]).EntityId);

            // ---- things get done
            await using (var c = new Ctx(connection, admin))
            {
                await c.Db.Set<ProjectPhoto>().Where(x => x.ProjectTime.ProjectId == s.Project).ExecuteUpdateAsync(x => x.SetProperty(p => p.DoneAtUtc, DateTime.UtcNow));
                await c.Db.Set<ProjectVideo>().Where(x => x.ProjectTime.ProjectId == s.Project).ExecuteUpdateAsync(x => x.SetProperty(p => p.DeliveryDate, Shamsi(1)));
                c.Db.Add(new ProjectStaff { TenantId = TenantId, CreatedById = 1, ProjectTimeId = s.Wedding1Time, StaffUserRoleId = s.SecretaryRole });
                var delivered = await c.Db.Set<Project>().SingleAsync(x => x.Id == s.Finished);
                delivered.StatusId = s.Success;
                await c.Db.SaveChangesAsync();
            }
            await Evaluate();
            active = await Active();
            Assert.Empty(active["photo_due"]);
            Assert.Empty(active["video_overdue"]);
            Assert.Contains("تحویل فردا است", Assert.Single(active["video_due"]).Detail); // a new date counts anew
            Assert.Empty(active["project_no_team"]);
            Assert.Empty(active["project_ready_step"]);

            // ---- nothing was ever texted, and off means off
            await using (var c = new Ctx(connection, admin))
                Assert.False(await c.Db.Set<AlertOutbox>().AnyAsync());
            await Switch(false);
            Assert.Empty(await Active());
        }
        finally
        {
            await setup.Db.Database.EnsureDeletedAsync();
        }
    }

    private static string Shamsi(int days) => AlertTime.ToTehran(DateTime.UtcNow).Date.AddDays(days).ToShamsi();

    private sealed record Seeded(long Project, long Designer, long SecondDesigner, long Editor, long SecretaryRole, long Wedding, long Wedding1, long Wedding1Time,
        long ReadyStep, long Finished, long Success);

    private static async Task<Seeded> Seed(StudioDbContext db)
    {
        async Task<T> Add<T>(T entity) where T : class
        {
            db.Add(entity);
            await db.SaveChangesAsync();
            return entity;
        }
        User U(string first, string last) => new()
        {
            TenantId = TenantId, CreatedById = 1, FirstName = first, LastName = last, UserName = Guid.NewGuid().ToString("N")[..10], Password = "x",
            Mobile = "0912" + Random.Shared.Next(1000000, 9999999), Active = true, Gender = Gender.Female
        };
        var designer = await Add(U("مریم", "طراح"));
        var second = await Add(U("سارا", "طراح"));
        var editor = await Add(U("نیما", "تدوینگر"));
        var secretary = await Add(U("نازنین", "منشی"));
        var secretaryRole = await Add(new UserRole { TenantId = TenantId, CreatedById = 1, UserId = secretary.Id, RoleId = (byte)Roles.Secretary, Active = true });
        await Add(new Permission { TenantId = TenantId, CreatedById = 1, UserRoleId = secretaryRole.Id, PageId = (short)Pages.AlertCenter });

        Item I(Categories category, string title, short priority = 0) => new(title) { TenantId = TenantId, CreatedById = 1, CategoryId = (short)category, Active = true, Priority = priority };
        var p1 = await Add(I(Categories.DesignerSteps, "انتخاب", 1));
        var p2 = await Add(I(Categories.DesignerSteps, "ادیت", 2));
        var ready = await Add(I(Categories.DesignerSteps, "آماده تحویل", 3));
        await Add(I(Categories.EditorSteps, "تدوین", 1));
        await Add(I(Categories.EditorSteps, "پایان", 2));
        await Add(I(Categories.AlbumSteps, "طرح آلبوم", 1));
        var wedding = await Add(I(Categories.ProjectType, "عروسی"));
        var birthday = await Add(I(Categories.ProjectType, "تولد"));
        var garden = await Add(I(Categories.Location, "باغ"));
        var hall = await Add(I(Categories.Hall, "سالن"));
        ProjectStatus S(string title, ProjectStatuses key) => new() { TenantId = TenantId, CreatedById = 1, Title = title, Description = "", Active = true, Priority = 1, Color = "#000", StepKey = key };
        var working = await Add(S("در حال کار", ProjectStatuses.ReadyForWorking));
        var success = await Add(S("موفق", ProjectStatuses.SuccessFinished));
        var father = await Add(new Person { TenantId = TenantId, CreatedById = 1, FirstName = "علی", LastName = "احمدی", Mobile = "09120000001", Gender = Gender.Male });
        var family = await Add(new Family { TenantId = TenantId, CreatedById = 1, Title = "خانواده احمدی", Active = true, Address = "x", FatherId = father.Id });

        ProjectTime T(string date) => new() { TenantId = TenantId, CreatedById = 1, Date = date, LocationId = garden.Id, HallId = hall.Id, Time = TimeSpan.FromHours(18) };
        Project P(string code, long type, long? photoStep, params ProjectTime[] times) => new()
        {
            TenantId = TenantId, CreatedById = 1, CreationTime = DateTime.Now.AddDays(-20), Title = code, Code = code, Description = "", FamilyId = family.Id, StatusId = working.Id,
            DesignerStepId = photoStep, ProjectTimes = times.ToList(),
            ProjectProjectTypes = [new ProjectProjectType { TenantId = TenantId, CreatedById = 1, ProjectTypeId = type }]
        };
        ProjectPhoto Photo(long worker, string date) => new() { TenantId = TenantId, CreatedById = 1, DesignerId = worker, DeliveryDate = date };
        ProjectVideo Film(string date, bool done = false) => new() { TenantId = TenantId, CreatedById = 1, Title = "کلیپ", EditorId = editor.Id, DeliveryDate = date, DoneAtUtc = done ? DateTime.UtcNow : null };

        // Photos of two designers (one near, one far), a late film and a finished late film, an album without a date.
        var time = T(Shamsi(-30));
        time.PhotosActive = time.VideosActive = time.AlbumActive = true;
        time.Photos = [Photo(designer.Id, Shamsi(2)), Photo(second.Id, Shamsi(9))];
        time.Videos = [Film(Shamsi(-3)), Film(Shamsi(-8), done: true)];
        time.Albums = [new ProjectAlbum { TenantId = TenantId, CreatedById = 1, DesignerId = designer.Id }];
        var project = await Add(P("A1", birthday.Id, p2.Id, time));

        // Late on paper, but the board says it is finished: only the «ready» rule may speak, once the step is chosen.
        var over = T(Shamsi(-60));
        over.PhotosActive = true;
        over.Photos = [Photo(designer.Id, Shamsi(-10))];
        var finished = await Add(P("B1", birthday.Id, ready.Id, over));
        await db.Set<ProductionTransition>().Where(x => x.ProjectId == finished.Id && x.Kind == ProductionTransitionKind.PhotoStage)
            .ExecuteUpdateAsync(x => x.SetProperty(t => t.EnteredAtUtc, DateTime.UtcNow.AddDays(-15)));

        ProjectTime Team(string date, params ProjectStaff[] staff) { var t = T(date); t.StaffsActive = true; t.Staffs = staff.ToList(); return t; }
        var wedding1 = await Add(P("W1", wedding.Id, null, Team(Shamsi(1)), Team(Shamsi(20))));
        await Add(P("W2", wedding.Id, null, Team(Shamsi(1), new ProjectStaff { TenantId = TenantId, CreatedById = 1, StaffUserRoleId = secretaryRole.Id })));
        await Add(P("N1", birthday.Id, null, Team(Shamsi(1))));

        await Add(new ProjectReturn
        {
            TenantId = TenantId, CreatedById = 1, ProjectId = project.Id, Kind = ProductionTransitionKind.PhotoStage, FromId = p2.Id, ToId = p1.Id, FromTitle = "ادیت", ToTitle = "انتخاب",
            Reason = "نور", IsCorrection = true, AtUtc = DateTime.UtcNow.AddMinutes(-5),
            Corrections = [new ProjectCorrection { TenantId = TenantId, CreatedById = 1, Work = ProjectWorkKind.Photo }]
        });

        Cheque C(string number, string due, ChequeStatuses status = ChequeStatuses.Pending)
        {
            var cheque = new Cheque
            {
                TenantId = TenantId, CreatedById = 1, FamilyId = family.Id, Amount = 3000000, CheckNumber = number, BankName = "ملت", OwnerName = "علی", DueDate = due,
                ReceivedDate = Shamsi(-40), ReceivedTime = "10:00", BatchId = Guid.NewGuid(), IdempotencyKey = number
            };
            if (status != ChequeStatuses.Pending)
                Assert.True(cheque.TryChangeStatus(status));
            return cheque;
        }
        db.AddRange(C("11", Shamsi(3)), C("12", Shamsi(4)), C("13", Shamsi(-1)), C("14", Shamsi(-5), ChequeStatuses.Bounced), C("15", Shamsi(-5), ChequeStatuses.Returned));
        await db.SaveChangesAsync();

        return new Seeded(project.Id, designer.Id, second.Id, editor.Id, secretaryRole.Id, wedding.Id, wedding1.Id,
            wedding1.ProjectTimes.Single(x => x.Date == Shamsi(1)).Id, ready.Id, finished.Id, success.Id);
    }
}
