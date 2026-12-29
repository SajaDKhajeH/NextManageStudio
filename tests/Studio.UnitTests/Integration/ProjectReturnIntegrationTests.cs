using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.CustomerProfile;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// A project that goes back, through the real commands and lists against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Everything is rolled back.
/// </summary>
public class ProjectReturnIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role { get; set; } = Roles.Admin;
        public bool IsStaffTeam => Role is Roles.Admin or Roles.Secretary;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class Tenancy(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = id };
    }

    private sealed class Log : IProjectActivityLogger
    {
        public List<(LogTypes Type, bool Ok, string Text)> Rows { get; } = [];
        public Task LogAsync(long projectId, string message, LogTypes logType, bool isSuccess, CancellationToken ct = default)
        {
            Rows.Add((logType, isSuccess, message));
            return Task.CompletedTask;
        }
    }

    private sealed class ProfileAccess : ICustomerProfileAccess
    {
        public Task<bool> CanViewAsync(CancellationToken ct) => Task.FromResult(false);
    }

    /// <summary>The step command asks only for the steps of its board.</summary>
    private sealed class Steps(IStudioUnitOfWork uow, ICurrentUserService user) : ISender
    {
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => (TResponse)(object)await new GetWorkerStepsQueryHandler(uow, user).Handle((GetWorkerStepsQuery)(object)request, ct);
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task A_step_back_is_explained_counted_shown_first_and_closed_again()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Current();
        var log = new Log();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("return test", "09120000000", $"ret-{Guid.NewGuid():N}"[..20] + ".test", "return test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);
            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var adminRole = await db.Set<UserRole>().IgnoreQueryFilters().FirstAsync(x => x.UserId == admin.Id);

            User NewUser(string name) => new() { FirstName = name, LastName = "کارمند", UserName = name, Password = "x", Mobile = "09120000001", CreatedById = admin.Id };
            User designer = NewUser("designer"), other = NewUser("other"), editor = NewUser("editor");
            db.AddRange(designer, other, editor);
            await db.SaveChangesAsync();
            UserRole RoleOf(User x, Roles role) => new() { UserId = x.Id, RoleId = (byte)role, CreatedById = admin.Id };
            UserRole designerRole = RoleOf(designer, Roles.Designer), otherRole = RoleOf(other, Roles.Designer), editorRole = RoleOf(editor, Roles.Editor);
            db.AddRange(designerRole, otherRole, editorRole);

            // Only our own steps and statuses count.
            foreach (var seededStep in await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.DesignerSteps || x.CategoryId == (short)Categories.EditorSteps
                         || x.CategoryId == (short)Categories.AlbumSteps).ToListAsync())
                seededStep.Active = false;
            Item NewItem(Categories category, string title, int priority = 0)
                => new() { CategoryId = (short)category, Title = title, Active = true, Priority = (short)priority, CreatedById = admin.Id };
            var photoSteps = Enumerable.Range(1, 4).Select(i => NewItem(Categories.DesignerSteps, "عکس" + i, i)).ToArray();
            var videoSteps = Enumerable.Range(1, 3).Select(i => NewItem(Categories.EditorSteps, "فیلم" + i, i)).ToArray();
            var albumSteps = Enumerable.Range(1, 2).Select(i => NewItem(Categories.AlbumSteps, "آلبوم" + i, i)).ToArray();
            Item type = NewItem(Categories.ProjectType, "نوزادی"), hall = NewItem(Categories.Hall, "سالن"), location = NewItem(Categories.Location, "لوکیشن");
            var family = new Family { Title = "خانواده", Active = true, Address = "", CreatedById = admin.Id };
            db.AddRange(photoSteps);
            db.AddRange(videoSteps);
            db.AddRange(albumSteps);
            db.AddRange(type, hall, location, family);
            foreach (var x in await db.Set<ProjectStatus>().ToListAsync())
                x.StepKey = Domain.Enums.ProjectStatuses.Undefined;
            ProjectStatus NewStatus(string title, int priority, Domain.Enums.ProjectStatuses key = Domain.Enums.ProjectStatuses.Undefined)
                => new() { Title = title, Description = "", Color = "", Priority = priority, Active = true, StepKey = key, CreatedById = admin.Id };
            var working = NewStatus("آماده‌سازی", 100, Domain.Enums.ProjectStatuses.ReadyForWorking);
            var shooting = NewStatus("عکاسی", 99);
            var printing = NewStatus("چاپ", 101);
            var finished = NewStatus("تحویل", 102, Domain.Enums.ProjectStatuses.SuccessFinished);
            db.AddRange(shooting, working, printing, finished);
            await db.SaveChangesAsync();

            foreach (var role in new[] { designerRole, otherRole, editorRole })
            {
                DataPermission Allow(DataPermissionCategories category, long rowId) => new()
                { UserRoleId = role.Id, Category = category, RowId = rowId, CanView = true, CanGoNext = true, CanGoPre = true, CreatedById = admin.Id };
                db.Add(Allow(DataPermissionCategories.ProjectType, type.Id));
                db.AddRange(photoSteps.Select(x => Allow(DataPermissionCategories.DesignerSteps, x.Id)));
                db.AddRange(videoSteps.Select(x => Allow(DataPermissionCategories.EditorSteps, x.Id)));
            }
            Project NewProject(string code, int day) => new()
            {
                Code = code, Title = "t" + code, Description = "", FamilyId = family.Id, StatusId = working.Id, CreatedById = admin.Id,
                CreationTime = new DateTime(2026, 1, day), DesignerStepId = photoSteps[2].Id, EditorStepId = videoSteps[2].Id,
                ProjectProjectTypes = [new ProjectProjectType { ProjectTypeId = type.Id, TenantId = tenantId, CreatedById = admin.Id }],
                ProjectTimes =
                [
                    new ProjectTime
                    {
                        Date = "1405/01/10", LocationId = location.Id, HallId = hall.Id, CreatedById = admin.Id, TenantId = tenantId, PhotosActive = true, VideosActive = true,
                        Photos = [new ProjectPhoto { DesignerId = designer.Id, CreatedById = admin.Id, TenantId = tenantId }],
                        Videos = [new ProjectVideo { Title = "کلیپ", EditorId = editor.Id, CreatedById = admin.Id, TenantId = tenantId }], Albums = []
                    }
                ]
            };
            Project old = NewProject("1", 1), recent = NewProject("2", 5);
            db.AddRange(old, recent);
            await db.SaveChangesAsync();

            void As(User who, UserRole role)
            {
                db.ChangeTracker.Clear();
                log.Rows.Clear();
                (user.UserId, user.UserRoleId, user.Role) = (who.Id, role.Id, (Roles)role.RoleId);
            }
            var store = new ProjectReturnStore(db);
            var recorder = new ProjectReturnRecorder(store, user);
            var projectAccess = new ProjectAccessService(uow, new Current { Role = Roles.Admin });
            async Task<Result<ChangeProjectWorkerStepResult>> Step(Project project, Item? target, ProjectReturnInput? why, CheckListCategories category = CheckListCategories.ProjectDesignerStep)
            {
                db.ChangeTracker.Clear();
                return await new ChangeProjectWorkerStepCommandHandler(uow, user, log, new Steps(uow, user), recorder)
                    .Handle(new() { Id = project.Id, TargetStepId = target?.Id ?? 0, Category = category, Return = why }, default);
            }
            async Task<Result> Status(Project project, ProjectStatus target, ProjectReturnInput? why)
            {
                db.ChangeTracker.Clear();
                var result = await new ChangeProjectStatusCommandHandler(uow, log, projectAccess, new Tenancy(tenantId), recorder)
                    .Handle(new(project.Id, target.Id, why), default);
                return result;
            }
            async Task<List<GetAllProjectsWithDetailForWorkerVM>> Board(CheckListCategories category = CheckListCategories.ProjectDesignerStep, int? take = null)
            {
                db.ChangeTracker.Clear();
                var result = await new GetAllProjectsWithDetailForWorkerQueryHandler(uow, user, store).Handle(new() { Category = category, TakePerStep = take }, default);
                Assert.True(result.Success, result.Message);
                return result.Data;
            }
            async Task<List<ProjectCorrectionDto>> Mine()
                => (await new GetOpenCorrectionsQueryHandler(store, user, projectAccess).Handle(new(), default)).Data;
            async Task<List<ProjectReturnDto>> History(Project project)
                => (await new GetProjectReturnsQueryHandler(uow, store, user, projectAccess).Handle(new(project.Id), default)).Data;
            ProjectReturnInput Because(string reason, bool? correction, params ProjectWorkKind[] works) => new() { Reason = reason, IsCorrection = correction, Works = [.. works] };

            // ---- a step back needs the reason and the answer; nothing moves without them
            As(admin, adminRole);
            foreach (var missing in new[] { null, Because("  ", true), Because("نور", null), Because(new string('x', 501), true) })
            {
                var refused = await Step(old, photoSteps[0], missing);
                Assert.Equal((false, ErrorType.Validation), (refused.Success, refused.ErrorType));
            }
            db.ChangeTracker.Clear();
            Assert.Equal(photoSteps[2].Id, await db.Set<Project>().Where(x => x.Id == old.Id).Select(x => x.DesignerStepId).SingleAsync());
            Assert.Empty(await History(old));

            // ---- a correction on the photo board: logged as its own kind, first in its step although the other card is newer
            Assert.True((await Step(recent, photoSteps[0], Because("مشتری نظرش عوض شد", false))).Success);
            Assert.True((await Step(old, photoSteps[0], Because(" نور عکس ۳ اصلاح شود ", true))).Success);
            Assert.All(log.Rows.TakeLast(2), x => Assert.Equal((LogTypes.StageReturn, true), (x.Type, x.Ok)));
            Assert.Contains("نور عکس ۳ اصلاح شود", log.Rows[^1].Text);
            Assert.Contains("«عکس3» به «عکس1»", log.Rows[^1].Text);

            As(designer, designerRole);
            var cards = await Board();
            Assert.Equal(["1", "2"], cards.Select(x => x.Code));
            Assert.Equal("1", Assert.Single(await Board(take: 1)).Code); // not cut off by the page either
            Assert.Equal((1, 1, true, "نور عکس ۳ اصلاح شود", "عکس3"),
                (cards[0].Returns.ReturnCount, cards[0].Returns.CorrectionCount, cards[0].Returns.Open.IsCorrection, cards[0].Returns.Open.Reason, cards[0].Returns.Open.From));
            Assert.Equal((1, 0, false), (cards[1].Returns.ReturnCount, cards[1].Returns.CorrectionCount, cards[1].Returns.Open.IsCorrection));
            Assert.Empty(cards[1].Returns.OpenWorks);
            var waiting = Assert.Single(await Mine()); // a return that is no correction does not call anyone
            Assert.Equal(("1", ProjectWorkKind.Photo, "designer کارمند", "خانواده"), (waiting.Code, waiting.Work, waiting.Workers, waiting.Family));
            As(other, otherRole);
            Assert.Empty(await Mine());
            Assert.Empty(await History(old)); // not their work
            Assert.False((await Step(old, null, Because("x", false))).Success);
            As(editor, editorRole);
            Assert.Empty(await Mine());
            Assert.All(await Board(CheckListCategories.ProjectEditorStep), x => Assert.Null(x.Returns)); // the photo board's matter

            // ---- one step forward is not there yet; back at the step it left, it is over but still counted
            As(designer, designerRole);
            Assert.True((await Step(old, photoSteps[1], null)).Success);
            Assert.NotNull((await Board()).Single(x => x.Code == "1").Returns.Open);
            Assert.True((await Step(old, photoSteps[2], null)).Success);
            var over = (await Board()).Single(x => x.Code == "1").Returns;
            Assert.Equal((1, 1, true, 0), (over.ReturnCount, over.CorrectionCount, over.Open == null, over.OpenWorks.Count));
            Assert.Empty(await Mine());

            // ---- the project's status goes back: the office says whose work has to be corrected
            As(admin, adminRole);
            Assert.True((await Status(old, printing, null)).Success);
            Assert.Equal(LogTypes.ProjectStatusChange, log.Rows[^1].Type);
            Assert.Equal([ProjectWorkKind.Photo, ProjectWorkKind.Video], (await store.WorksAsync(old.Id, default)).Select(x => x.Work));
            Assert.False((await Status(old, working, null)).Success);
            Assert.False((await Status(old, working, Because("موسیقی", true))).Success);
            Assert.False((await Status(old, working, Because("موسیقی", true, ProjectWorkKind.Album))).Success); // no album in it
            db.ChangeTracker.Clear();
            Assert.Equal(printing.Id, await db.Set<Project>().Where(x => x.Id == old.Id).Select(x => x.StatusId).SingleAsync());
            Assert.True((await Status(old, working, Because("موسیقی عوض شود", true, ProjectWorkKind.Video))).Success);
            Assert.Equal(LogTypes.StageReturn, log.Rows[^1].Type);

            db.ChangeTracker.Clear();
            var list = await new GetAllProjectsWithDetailQueryHandler(uow, new ProfileAccess(), store).Handle(new() { }, default);
            Assert.True(list.Success, list.Message);
            var mark = list.Data.Projects.Single(x => x.Code == "1").Returns;
            Assert.Equal((2, 2, "موسیقی عوض شود", "admin"), (mark.ReturnCount, mark.CorrectionCount, mark.Open.Reason, mark.Open.By == "" ? "" : "admin"));
            Assert.Equal([ProjectWorkKind.Video], mark.OpenWorks);

            As(designer, designerRole);
            Assert.Empty(await Mine());
            Assert.Null((await Board()).Single(x => x.Code == "1").Returns.Open);
            Assert.Single(await History(old)); // the video return is not the designer's
            var one = (ProjectWorkKind? work) => new GetProjectReturnMarkQueryHandler(uow, store, user, projectAccess).Handle(new(old.Id, work), default);
            Assert.Null((await one(ProjectWorkKind.Photo)).Data.Open);
            Assert.Equal(ErrorType.Forbidden, (await one(ProjectWorkKind.Video)).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await one(null)).ErrorType);
            As(editor, editorRole);
            Assert.Equal("موسیقی عوض شود", (await one(ProjectWorkKind.Video)).Data.Open.Reason);
            Assert.Equal("موسیقی عوض شود", Assert.Single(await Mine()).Reason);
            Assert.Equal("1", (await Board(CheckListCategories.ProjectEditorStep))[0].Code);

            // ---- «اصلاح انجام شد»: only by who works on it, and the card does not move
            var correct = () => new MarkCorrectedCommandHandler(uow, recorder, user, projectAccess, log).Handle(new(old.Id, ProjectWorkKind.Video), default);
            As(designer, designerRole);
            Assert.Equal(ErrorType.Forbidden, (await correct()).ErrorType);
            As(editor, editorRole);
            Assert.True((await correct()).Success);
            Assert.Contains("اصلاحیه فیلم انجام شد", log.Rows[^1].Text);
            Assert.True((await correct()).Success); // twice changes nothing
            Assert.Empty(await Mine());
            Assert.Null((await Board(CheckListCategories.ProjectEditorStep)).Single(x => x.Code == "1").Returns.Open);
            var done = Assert.Single(Assert.Single(await History(old)).Works);
            Assert.Equal((ProjectWorkKind.Video, "editor کارمند", true), (done.Work, done.DoneBy, done.DoneOn != null));

            // ---- sent back to before the preparation: the card is on the board of who corrects it, and only there. The correction
            // ends when the status is past the preparation, not when the project is only ready for it again
            As(admin, adminRole);
            Assert.True((await Status(recent, shooting, Because("یک عکس دوباره گرفته شود", true, ProjectWorkKind.Photo))).Success);
            As(designer, designerRole);
            Assert.Equal([ProjectWorkKind.Photo], (await Board()).Single(x => x.Code == "2").Returns.OpenWorks);
            As(editor, editorRole);
            Assert.DoesNotContain(await Board(CheckListCategories.ProjectEditorStep), x => x.Code == "2");
            As(admin, adminRole);
            Assert.True((await Status(recent, working, null)).Success);
            As(designer, designerRole);
            Assert.Equal([ProjectWorkKind.Photo], (await Board()).Single(x => x.Code == "2").Returns.OpenWorks);
            As(admin, adminRole);
            Assert.True((await Status(recent, printing, null)).Success);
            As(designer, designerRole);
            Assert.Empty(await Mine());
            Assert.DoesNotContain(await Board(), x => x.Code == "2");

            // ---- giving the card back to the free projects is a step back too; from the first step it is not
            As(designer, designerRole);
            Assert.False((await Step(old, null, null)).Success);
            Assert.True((await Step(old, null, Because("دوباره از اول", true))).Success);
            Assert.True((await Step(recent, null, null)).Success); // stood in the first step

            // ---- the finished project leaves nothing open; a failed one is not shown while it is failed
            As(admin, adminRole);
            db.ChangeTracker.Clear();
            Assert.Single(await Mine());
            await db.Set<Project>().Where(x => x.Id == old.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.IsFailed, true));
            Assert.Empty(await Mine());
            await db.Set<Project>().Where(x => x.Id == old.Id).ExecuteUpdateAsync(x => x.SetProperty(p => p.IsFailed, false));
            Assert.True((await Status(old, finished, null)).Success);
            db.ChangeTracker.Clear();
            Assert.Empty(await Mine());
            Assert.False(await db.Set<ProjectReturn>().AnyAsync(x => x.ProjectId == old.Id && x.EndedAtUtc == null));
            Assert.Equal([ProductionTransitionKind.PhotoStage, ProductionTransitionKind.ProjectStatus, ProductionTransitionKind.PhotoStage], (await History(old)).Select(x => x.Kind));
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
