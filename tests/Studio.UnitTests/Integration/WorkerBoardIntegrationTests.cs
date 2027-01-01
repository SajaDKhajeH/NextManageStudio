using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Projects;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;
using Studio.Application.Features.ProjectWorker.Command.SetWorkDone;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerProjectTimes;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Application.Features.CustomerProfile;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The photo / video / album preparation boards against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all
/// migrations applied). Seeds a throw-away tenant inside the test's own transaction and rolls it back.
/// </summary>
public class WorkerBoardIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role { get; set; } = Roles.Admin;
        public bool IsStaffTeam { get; set; } = true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class NoLog : IProjectActivityLogger
    {
        public Task LogAsync(long projectId, string message, LogTypes logType, bool isSuccess, CancellationToken ct = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task Boards_filter_count_and_page_each_step()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Current();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("board test", "09120000000", $"brd-{Guid.NewGuid():N}"[..20] + ".test", "board test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);

            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var adminRole = await db.Set<UserRole>().IgnoreQueryFilters().FirstAsync(x => x.UserId == admin.Id);
            User NewUser(string name) => new() { FirstName = name, LastName = "کارمند", UserName = name, Password = "x", Mobile = "09120000001", CreatedById = admin.Id };
            var leaver = NewUser("leaver");
            var worker = NewUser("worker");
            db.AddRange(leaver, worker);
            await db.SaveChangesAsync();
            var workerRole = new UserRole { UserId = worker.Id, RoleId = (byte)Roles.Designer, CreatedById = admin.Id };
            db.Add(workerRole);

            Item NewItem(Categories category, string title, int priority = 0)
                => new() { CategoryId = (short)category, Title = title, Active = true, Priority = (short)priority, CreatedById = admin.Id };
            // steps of our own, ahead of any seeded ones
            var designerSteps = new[] { NewItem(Categories.DesignerSteps, "d1", -20), NewItem(Categories.DesignerSteps, "d2", -10) };
            var editorSteps = new[] { NewItem(Categories.EditorSteps, "e1", -20), NewItem(Categories.EditorSteps, "e2", -10) };
            var albumSteps = new[] { NewItem(Categories.AlbumSteps, "a1", -20), NewItem(Categories.AlbumSteps, "a2", -10) };
            var typeA = NewItem(Categories.ProjectType, "نوزادی");
            var typeB = NewItem(Categories.ProjectType, "عروسی");
            var hall = NewItem(Categories.Hall, "سالن");
            var location = NewItem(Categories.Location, "لوکیشن");
            var family = new Family { Title = "خانواده", Active = true, Address = "", CreatedById = admin.Id };
            db.AddRange(designerSteps);
            db.AddRange(editorSteps);
            db.AddRange(albumSteps);
            db.AddRange(typeA, typeB, hall, location, family);
            await db.SaveChangesAsync();

            var working = await db.Set<ProjectStatus>().OrderBy(x => x.Id).FirstAsync();
            var albumReady = await db.Set<ProjectStatus>().OrderBy(x => x.Id).Skip(1).FirstAsync();
            foreach (var other in await db.Set<ProjectStatus>().ToListAsync())
                other.StepKey = Domain.Enums.ProjectStatuses.Undefined;
            working.StepKey = Domain.Enums.ProjectStatuses.ReadyForWorking;
            albumReady.StepKey = Domain.Enums.ProjectStatuses.ReadyForAlbum;

            DataPermission Allow(DataPermissionCategories category, long rowId)
                => new() { UserRoleId = workerRole.Id, Category = category, RowId = rowId, CanView = true, CreatedById = admin.Id };
            db.AddRange(
                Allow(DataPermissionCategories.ProjectType, typeA.Id),
                Allow(DataPermissionCategories.DesignerSteps, designerSteps[1].Id),
                Allow(DataPermissionCategories.EditorSteps, editorSteps[0].Id),
                Allow(DataPermissionCategories.AlbumSteps, albumSteps[0].Id));
            await db.SaveChangesAsync();

            ProjectTime Time(string date, long? workerId)
            {
                var time = new ProjectTime
                {
                    Date = date, LocationId = location.Id, HallId = hall.Id, CreatedById = admin.Id, TenantId = tenantId,
                    PhotosActive = true, VideosActive = true, AlbumActive = true,
                    Photos = new List<ProjectPhoto> { new() { DesignerId = workerId, CreatedById = admin.Id, TenantId = tenantId } },
                    Videos = new List<ProjectVideo>(), Albums = new List<ProjectAlbum>()
                };
                return time;
            }
            Project NewProject(string code, ProjectStatus status, int day, long creatorId, params ProjectTime[] times) => new()
            {
                Code = code, Title = "t" + code, Description = "", FamilyId = family.Id, StatusId = status.Id,
                CreatedById = creatorId, CreationTime = new DateTime(2026, 1, day, 10, 30, 0), ProjectTimes = times.ToList(),
                ProjectProjectTypes = new List<ProjectProjectType> { new() { ProjectTypeId = typeA.Id, TenantId = tenantId, CreatedById = admin.Id } }
            };

            var p2 = NewProject("2", working, 1, admin.Id, Time("1405/01/10", null), Time("1405/02/10", null));
            var p10 = NewProject("10", working, 2, admin.Id, Time("1405/01/11", worker.Id));
            var p3 = NewProject("3", working, 3, admin.Id, Time("1405/01/09", null)); // photos and film switched on, nothing entered
            p3.ProjectTimes.Single().Photos.Clear();
            var p4 = NewProject("4", working, 4, leaver.Id, Time("1405/01/12", admin.Id));
            var p5 = NewProject("5", albumReady, 5, admin.Id, Time("1405/01/13", null));
            p2.ProjectProjectTypes.Add(new ProjectProjectType { ProjectTypeId = typeB.Id, TenantId = tenantId, CreatedById = admin.Id });
            p10.DesignerStepId = designerSteps[1].Id;
            p10.EditorStepId = editorSteps[1].Id;
            p10.IsForce = true;
            db.AddRange(p2, p10, p3, p4, p5);
            await db.SaveChangesAsync();
            Transaction Money(Project project, decimal debit, decimal credit) => new()
            {
                FamilyId = family.Id, ProjectId = project.Id, BedPrice = debit, BesPrice = credit, PriceUnit = "T", Date = "1405/01/10",
                MiladiDate = new DateTime(2026, 1, 1), PayRegard = PayRegards.ScheduleDeposit, Description = "", CreatedById = admin.Id
            };
            db.AddRange(Money(p2, 500, 0), Money(p2, 0, 200), Money(p10, 0, 50));
            leaver.Deleted = true;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            async Task<List<GetAllProjectsWithDetailForWorkerVM>> Run(GetAllProjectsWithDetailForWorkerQuery query)
            {
                // The access is kept for one request, so each run has its own.
                var handler = new GetAllProjectsWithDetailForWorkerQueryHandler(uow, user, new ProjectReturnStore(db), new CustomerProfileAccess(uow, user));
                var result = await handler.Handle(query, default);
                Assert.True(result.Success, result.Message);
                return result.Data;
            }
            static string Codes(IEnumerable<GetAllProjectsWithDetailForWorkerVM> items) => string.Join(",", items.Select(x => x.Code));

            user.Role = Roles.Admin;
            user.IsStaffTeam = true;
            user.UserId = admin.Id;
            user.UserRoleId = adminRole.Id;
            GetAllProjectsWithDetailForWorkerQuery Designer() => new() { Category = CheckListCategories.ProjectDesignerStep };

            var all = await Run(Designer());
            Assert.Equal("4,3,2,10", Codes(all.OrderBy(x => x.StatusId))); // grouped by step, newest first inside it
            var first = designerSteps[0].Id;
            Assert.Equal("leaver کارمند", all.Single(x => x.Code == "4").Creator);
            Assert.Equal(300, all.Single(x => x.Code == "2").DebtAmount);
            Assert.Equal("خانواده(نوزادی-عروسی)", all.Single(x => x.Code == "2").Title);
            Assert.Equal(0, all.Single(x => x.Code == "3").TimeCount);
            Assert.All(all, x => Assert.Equal(x.StatusId == first ? 3 : 1, x.StepTotal));

            var paged = await Run(new() { Category = CheckListCategories.ProjectDesignerStep, TakePerStep = 2 });
            Assert.Equal("4,3,10", Codes(paged.OrderBy(x => x.StatusId)));
            Assert.All(paged, x => Assert.Equal(x.StatusId == first ? 3 : 1, x.StepTotal));

            async Task<string> Column(string sort, int take) => Codes(await Run(new()
            { Category = CheckListCategories.ProjectDesignerStep, StepId = first, SortBy = sort, TakePerStep = take }));
            Assert.Equal("2,3", await Column("oldest", 2));
            Assert.Equal("2,3,4", await Column("code", 10));
            Assert.Equal("4,3,2", await Column("newest", -1));

            Assert.Equal("10", Codes(await Run(new() { Category = CheckListCategories.ProjectDesignerStep, SearchText = "10" }))); // search by code

            // By project type: a project of two types is found by either, and the step totals follow.
            async Task<string> OfType(long typeId, CheckListCategories category = CheckListCategories.ProjectDesignerStep)
                => Codes((await Run(new() { Category = category, ProjectTypeId = typeId })).OrderBy(x => x.StatusId));
            Assert.Equal("2", await OfType(typeB.Id));
            Assert.Equal("4,3,2,10", await OfType(typeA.Id));
            Assert.Equal("2", await OfType(typeB.Id, CheckListCategories.ProjectEditorStep));
            Assert.Equal("", await OfType(typeB.Id, CheckListCategories.ProjectAlbumStep));
            Assert.Equal("5", await OfType(typeA.Id, CheckListCategories.ProjectAlbumStep));
            Assert.Equal(1, Assert.Single(await Run(new() { Category = CheckListCategories.ProjectDesignerStep, ProjectTypeId = typeB.Id })).StepTotal);

            // The customer's file opens for the manager, and for a secretary with that page. Nobody else ever gets the link, whatever was granted.
            async Task<(bool, long?)> Link() => (await Run(Designer())).Select(x => (x.CanViewCustomerProfile, x.FamilyId)).Distinct().Single();
            Assert.Equal((true, family.Id), await Link());
            (user.Role, user.IsStaffTeam, user.UserId, user.UserRoleId) = (Roles.Secretary, true, worker.Id, workerRole.Id);
            Assert.Equal((false, null), await Link());
            db.Add(new Permission { UserRoleId = workerRole.Id, PageId = (short)Pages.CustomerProfile, CreatedById = admin.Id });
            await db.SaveChangesAsync();
            Assert.Equal((true, family.Id), await Link());
            foreach (var role in Enum.GetValues<Roles>().Where(x => x is not (Roles.Admin or Roles.Secretary)))
            {
                (user.Role, user.IsStaffTeam) = (role, false);
                Assert.False(await new CustomerProfileAccess(uow, user).CanViewAsync(default));
            }
            user.Role = Roles.Designer;
            Assert.Equal((false, null), await Link());
            (user.Role, user.IsStaffTeam, user.UserId, user.UserRoleId) = (Roles.Admin, true, admin.Id, adminRole.Id);

            // Two designers, each with a time of one project.
            var p6 = NewProject("6", working, 6, admin.Id, Time("1405/03/02", worker.Id), Time("1405/03/01", admin.Id));
            var photos = p6.ProjectTimes.Select(x => x.Photos.Single()).ToList();
            (photos[0].DeliveryDate, photos[0].SelectCount, photos[0].DesignerDescription, photos[0].Codes) = ("1405/03/20", 12, "روشن", ["001", "002"]);
            (photos[1].DeliveryDate, photos[1].SelectCount) = ("1405/03/15", 30);
            db.Add(p6);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            async Task<GetAllProjectsWithDetailForWorkerVM> Six() => (await Run(Designer())).Single(x => x.Code == "6");
            async Task<WorkerProjectTimesDto> Times()
            {
                var result = await new GetWorkerProjectTimesQueryHandler(uow, user, new ProjectAccessService(uow, user))
                    .Handle(new() { ProjectId = p6.Id, Category = CheckListCategories.ProjectDesignerStep }, default);
                Assert.True(result.Success, result.Message);
                return result.Data;
            }
            async Task<Result> Mark(bool done, params long[] ids)
            {
                db.ChangeTracker.Clear();
                var result = await new SetWorkDoneCommandHandler(uow, user, new ProjectAccessService(uow, user), new NoLog())
                    .Handle(new() { ProjectId = p6.Id, WorkIds = [.. ids], Done = done, Category = CheckListCategories.ProjectDesignerStep }, default);
                db.ChangeTracker.Clear();
                return result;
            }

            var card = await Six();
            Assert.Equal((2, 0, "1405/03/15", true, 42), (card.TimeCount, card.DoneTimeCount, card.DeliveryDate, card.Overdue, card.SelectedPhotoCount));
            var office = await Times();
            Assert.Equal(["1405/03/01", "1405/03/02"], office.Times.Select(x => x.Date)); // by day
            Assert.Equal(0, office.OtherTimes);
            Assert.Equal("6", Codes(await Run(new() { Category = CheckListCategories.ProjectDesignerStep, OnlyOverdue = true })));
            Assert.Equal("6", Codes(await Run(new() { Category = CheckListCategories.ProjectDesignerStep, StepId = first, SortBy = "nearDeadline", TakePerStep = 1 })));

            // The designer sees and marks their own time only.
            (user.Role, user.IsStaffTeam, user.UserId, user.UserRoleId) = (Roles.Designer, false, worker.Id, workerRole.Id);
            var own = await Times();
            var work = Assert.Single(Assert.Single(own.Times).Works);
            Assert.Equal((1, photos[0].Id, "روشن", true, false), (own.OtherTimes, work.Id, work.Description, work.Overdue, work.Done));
            Assert.Equal(["001", "002"], work.Codes);
            Assert.False((await Mark(true, photos[1].Id)).Success);
            Assert.False((await Mark(true, photos[0].Id, photos[1].Id)).Success); // all or nothing
            Assert.False(Assert.Single(Assert.Single((await Times()).Times).Works).Done);
            Assert.True((await Mark(true, photos[0].Id)).Success);
            work = Assert.Single(Assert.Single((await Times()).Times).Works);
            Assert.Equal((true, false, "worker کارمند"), (work.Done, work.Overdue, work.DoneBy));
            var firstMark = await db.Set<ProjectPhoto>().Where(x => x.Id == photos[0].Id).Select(x => x.DoneAtUtc).SingleAsync();
            Assert.True((await Mark(true, photos[0].Id)).Success);
            Assert.Equal(firstMark, await db.Set<ProjectPhoto>().Where(x => x.Id == photos[0].Id).Select(x => x.DoneAtUtc).SingleAsync()); // the first day stays

            (user.Role, user.IsStaffTeam, user.UserId, user.UserRoleId) = (Roles.Admin, true, admin.Id, adminRole.Id);
            card = await Six();
            Assert.Equal((2, 1, "1405/03/15", true), (card.TimeCount, card.DoneTimeCount, card.DeliveryDate, card.Overdue));
            Assert.True((await Mark(true, photos[1].Id)).Success);
            card = await Six();
            Assert.Equal((2, (string?)null, false), (card.DoneTimeCount, card.DeliveryDate, card.Overdue));
            Assert.Empty(await Run(new() { Category = CheckListCategories.ProjectDesignerStep, OnlyOverdue = true }));
            Assert.True((await Mark(false, photos[1].Id)).Success);
            Assert.Equal(1, (await Six()).DoneTimeCount);
            Assert.False((await Mark(true, 987654321)).Success);

            // The other two boards read their own tables.
            foreach (var category in new[] { CheckListCategories.ProjectAlbumStep, CheckListCategories.ProjectEditorStep })
            {
                await Run(new() { Category = category, OnlyOverdue = true, SortBy = "nearDeadline" });
                Assert.True((await new GetWorkerProjectTimesQueryHandler(uow, user, new ProjectAccessService(uow, user))
                    .Handle(new() { ProjectId = p6.Id, Category = category }, default)).Success);
            }

            // The card carries every time with its own work, by day; a designer gets their own and the unassigned.
            var albumType = NewItem(Categories.AlbumType, "لاکچری");
            var albumSize = NewItem(Categories.AlbumSize, "30x30");
            db.AddRange(albumType, albumSize);
            await db.SaveChangesAsync();
            var p7 = NewProject("7", albumReady, 7, admin.Id, Time("1405/04/02", null), Time("1405/04/01", null), Time("1405/04/03", null));
            var albumTimes = p7.ProjectTimes.ToList();
            ProjectAlbum Album(long? designerId) => new() { DesignerId = designerId, CreatedById = admin.Id, TenantId = tenantId };
            var full = Album(worker.Id);
            (full.TypeId, full.SizeId, full.PageCount, full.ExtraPageCount, full.Description) = (albumType.Id, albumSize.Id, 20, 3, "جلد چرم");
            albumTimes[0].Albums.Add(full);
            albumTimes[1].Albums.Add(Album(admin.Id));
            albumTimes[2].Albums.Add(Album(worker.Id));
            albumTimes[2].AlbumActive = false; // switched off, so it is not on the board
            db.Add(p7);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            async Task<GetAllProjectsWithDetailForWorkerVM> AlbumCard(string code)
                => (await Run(new() { Category = CheckListCategories.ProjectAlbumStep })).Single(x => x.Code == code);
            var seven = await AlbumCard("7");
            Assert.Equal(["1405/04/01", "1405/04/02"], seven.Times.Select(x => x.Date));
            Assert.Equal(("لوکیشن", "سالن", 0), (seven.Times[0].Location, seven.Times[0].Hall, seven.OtherTimes));
            Assert.Equal("نوزادی", Assert.Single(seven.Types).Title);
            var empty = Assert.Single(seven.Times[0].Works);
            Assert.Equal((null, null, null, null, null), (empty.AlbumType, empty.AlbumSize, empty.PageCount, empty.ExtraPageCount, empty.Description));
            var entered = Assert.Single(seven.Times[1].Works);
            Assert.Equal(("لاکچری", "30x30", 20, 3, "worker کارمند", "جلد چرم"),
                (entered.AlbumType, entered.AlbumSize, entered.PageCount, entered.ExtraPageCount, entered.WorkerName, entered.Description));
            // An album was asked for but nothing is entered: the time is there, without work and not counted as finished.
            var five = await AlbumCard("5");
            Assert.Empty(Assert.Single(five.Times).Works);
            Assert.Equal((0, 0), (five.TimeCount, five.DoneTimeCount));
            // The photo board shows the photos of each time, and a time with nothing entered without work.
            var photoCards = await Run(Designer());
            Assert.Equal(["001", "002"], photoCards.Single(x => x.Code == "6").Times[1].Works.Single().Codes);
            Assert.Empty(Assert.Single(photoCards.Single(x => x.Code == "3").Times).Works);

            // One time with photos (film, an album) switched on is enough for the board; none, or no time at all, keeps the project off it.
            var none = NewProject("20", working, 8, admin.Id);
            var filmOnly = NewProject("21", working, 9, admin.Id, Time("1405/05/01", null), Time("1405/05/02", null));
            var photoOnly = NewProject("22", working, 10, admin.Id, Time("1405/05/03", null), Time("1405/05/04", null));
            foreach (var time in filmOnly.ProjectTimes)
                time.PhotosActive = false;
            filmOnly.ProjectTimes.First().VideosActive = false;
            foreach (var time in photoOnly.ProjectTimes)
                time.VideosActive = false;
            photoOnly.ProjectTimes.First().PhotosActive = false;
            var noAlbum = NewProject("23", albumReady, 11, admin.Id, Time("1405/05/05", null));
            noAlbum.ProjectTimes.Single().AlbumActive = false;
            var oneAlbum = NewProject("24", albumReady, 12, admin.Id, Time("1405/05/06", null), Time("1405/05/07", null));
            oneAlbum.ProjectTimes.First().AlbumActive = false;
            db.AddRange(none, filmOnly, photoOnly, noAlbum, oneAlbum);
            await db.SaveChangesAsync();
            var back = new ProjectReturn
            {
                ProjectId = filmOnly.Id, Kind = ProjectWorkKinds.Board(ProjectWorkKind.Photo), FromTitle = "d2", ToTitle = "d1", Reason = "نور", IsCorrection = true,
                AtUtc = DateTime.UtcNow, CreatedById = admin.Id, Corrections = [new ProjectCorrection { Work = ProjectWorkKind.Photo, CreatedById = admin.Id }]
            };
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            async Task<string[]> New(CheckListCategories category) => [.. (await Run(new() { Category = category })).Select(x => x.Code).Where(x => x.StartsWith('2') && x.Length == 2).Order()];
            Assert.Equal(["22"], await New(CheckListCategories.ProjectDesignerStep));
            Assert.Equal(["21"], await New(CheckListCategories.ProjectEditorStep));
            Assert.Equal(["24"], await New(CheckListCategories.ProjectAlbumStep));
            // A correction that still waits stays on the board, so it can be closed.
            db.Add(back);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            Assert.Equal(["21", "22"], await New(CheckListCategories.ProjectDesignerStep));
            (user.Role, user.IsStaffTeam, user.UserId, user.UserRoleId) = (Roles.Designer, false, worker.Id, workerRole.Id);
            seven = await AlbumCard("7");
            Assert.Equal((full.Id, 1), (Assert.Single(Assert.Single(seven.Times).Works).Id, seven.OtherTimes));
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
