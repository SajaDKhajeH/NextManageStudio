using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Application.Features.StaffPay;
using Studio.Application.Features.StaffPay.Engine;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.StaffPay;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Export;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Staff pay against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied): the rates, the
/// month and who may see the team's fees in a project. Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class StaffPayIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService, ICurrentTenantService
    {
        public long UserId { get; set; } = 1;
        public long UserRoleId => 0;
        public Roles Role { get; set; } = Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
        public int TenantId { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = TenantId, TenantName = "استودیو تست" };
    }

    private sealed class NoEvents : IDomainEventDispatcher
    {
        public Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class Toman : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => Task.FromResult((TResponse)(object)"1");
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Studio(StudioDbContext db, StudioUnitOfWork uow, Current me)
    {
        public StudioDbContext Db => db;
        public StudioUnitOfWork Uow => uow;
        public Current Me => me;
        public StaffPayStore Store { get; } = new(db);
        public StaffPayWriter Writer { get; } = new(uow, me);
        public long HallId, LocationId, FamilyId, TypeId, StatusId;
        public UserRole Photographer = null!, Second = null!, Designer = null!, Secretary = null!;

        public async Task<Result> Do(Func<Task<Result>> action)
        {
            db.ChangeTracker.Clear();
            var result = await action();
            db.ChangeTracker.Clear();
            return result;
        }

        public Task<Result> Rule(UserRole of, StaffPayWork work, Action<SaveStaffPayRuleCommand> set, string from)
        {
            var command = new SaveStaffPayRuleCommand { RoleId = of.RoleId, Work = work, EffectiveFrom = from };
            set(command);
            var checkedRule = new SaveStaffPayRuleCommandValidator().Validate(command);
            Assert.True(checkedRule.IsValid, string.Join("; ", checkedRule.Errors));
            return Do(() => new SaveStaffPayRuleCommandHandler(uow, Store, Writer, me).Handle(command, default));
        }

        public async Task<StaffPayMonthDto> Month(string? month)
        {
            db.ChangeTracker.Clear();
            var result = await new GetStaffPayMonthQueryHandler(uow, Store, me).Handle(new(month!), default);
            Assert.True(result.Success, result.Message);
            return result.Data;
        }

        public async Task Ok(Task<Result> action)
        {
            var result = await action;
            Assert.True(result.Success, result.Message);
        }
    }

    private static async Task RunAsync(Func<Studio, Task> test)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped
        var me = new Current();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options, me, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("pay test", "09120000000", $"pay-{Guid.NewGuid():N}"[..20] + ".test", "pay test", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(me.TenantId = created.Data.TenantId);
            me.UserId = (await db.Set<User>().SingleAsync(x => x.UserName == "admin")).Id;

            UserRole Person(string name, Roles role) => new()
            {
                RoleId = (byte)role, Active = true,
                User = new User { FirstName = name, LastName = "تست", UserName = name, Password = "x", Active = true }
            };
            var studio = new Studio(db, uow, me)
            {
                Photographer = Person("ali", Roles.Photographer), Second = Person("reza", Roles.Photographer),
                Designer = Person("sara", Roles.Designer), Secretary = Person("mina", Roles.Secretary)
            };
            var location = new Item { CategoryId = (short)Categories.Location, Title = "شعبه", Active = true };
            var family = new Family { Title = "خانواده", Active = true, Address = "" };
            db.AddRange(location, family, studio.Photographer, studio.Second, studio.Designer, studio.Secretary);
            await db.SaveChangesAsync();
            var hall = new Item { CategoryId = (short)Categories.Hall, Title = "A", Active = true, ParentId = location.Id };
            db.Add(hall);
            await db.SaveChangesAsync();
            (studio.LocationId, studio.HallId, studio.FamilyId) = (location.Id, hall.Id, family.Id);
            studio.TypeId = await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.ProjectType).Select(x => x.Id).FirstAsync();
            studio.StatusId = await db.Set<ProjectStatus>().OrderBy(x => x.Priority).Select(x => x.Id).FirstAsync();
            await test(studio);
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }

    [Fact]
    public Task The_month_explains_every_amount_and_loses_nothing() => RunAsync(async s =>
    {
        // Sessions in the month before this one, so all of them are over; the design is finished today.
        var today = StaffPayText.Today();
        var month = ExecutionRules.Day(DateTime.UtcNow.AddDays(-int.Parse(today[8..]) - 5))[..7];
        Assert.False((await s.Month(null)).Configured);
        Assert.False((await s.Rule(s.Photographer, StaffPayWork.Time, x => (x.Method, x.Rate) = (StaffPayMethod.PerUnit, 100), $"{month}/01")).Success);

        var steps = await s.Db.Set<Item>().Where(x => x.CategoryId == (short)Categories.DesignerSteps).OrderBy(x => x.Priority).ThenBy(x => x.Id).ToListAsync();
        var done = steps[^1].Id;
        await s.Ok(s.Do(() => new SaveStaffPaySettingsCommandHandler(s.Uow, s.Store, s.Writer, s.Me).Handle(new($"{month}/01", done, null, null), default)));

        ProjectStaff Staff(UserRole of, decimal fee = 0) => new() { StaffUserRoleId = of.Id, Fee = new IranianMoney(fee) };
        var project = new Project
        {
            Title = "p", Code = "P-1", Description = "", StatusId = s.StatusId, FamilyId = s.FamilyId, ProjectProjectTypes = [new() { ProjectTypeId = s.TypeId }],
            ProjectTimes =
            [
                new()
                {
                    Date = $"{month}/05", Time = TimeSpan.FromHours(10), Duration = 60, LocationId = s.LocationId, HallId = s.HallId, StaffsActive = true, PhotosActive = true,
                    Staffs = [Staff(s.Photographer), Staff(s.Second, 700)],
                    Photos = [new() { DesignerId = s.Designer.UserId, SelectCount = 10 }, new() { DesignerId = s.Designer.UserId }]
                }
            ]
        };
        s.Db.Add(project);
        await s.Db.SaveChangesAsync();
        var invoice = new Invoice
        {
            Guid = Guid.NewGuid(), FamilyId = s.FamilyId, ProjectId = project.Id, InvoiceNumber = 1, Date = $"{month}/05", DateMiladi = DateTime.UtcNow, SumPrice = 2000, SumDiscount = 500
        };
        var paid = new Transaction
        {
            FamilyId = s.FamilyId, ProjectId = project.Id, PayRegard = PayRegards.CustomerPay, BesPrice = 600, Date = $"{month}/06", MiladiDate = DateTime.UtcNow, PriceUnit = "IRT",
            Allocations = [new() { Invoice = invoice, Amount = 600 }]
        };
        s.Db.AddRange(invoice, paid);
        await s.Db.SaveChangesAsync();
        var photos = project.ProjectTimes.Single().Photos.Select(x => (x.Id, x.SelectCount)).ToList();

        // Before any rule: the fee typed in the project counts, everything else is listed as not calculated.
        var bare = await s.Month(month);
        Assert.Equal(700, Assert.Single(bare.People.SelectMany(x => x.Lines)).Amount);
        Assert.Contains(bare.Issues, x => x.Code == PayIssueCode.NoRule && x.UserId == s.Photographer.UserId);

        // The photographer has ten percent of what the customer pays; the designer 5 per photo (first saved as 4).
        await s.Ok(s.Rule(s.Photographer, StaffPayWork.Time, x => (x.Method, x.Rate) = (StaffPayMethod.Percent, 10), $"{month}/01"));
        await s.Ok(s.Rule(s.Designer, StaffPayWork.Photo, x => (x.Method, x.Unit, x.Rate) = (StaffPayMethod.PerUnit, StaffPayUnit.SelectedPhoto, 4), $"{month}/01"));
        await s.Ok(s.Rule(s.Designer, StaffPayWork.Photo, x => (x.Method, x.Unit, x.Rate) = (StaffPayMethod.PerUnit, StaffPayUnit.SelectedPhoto, 5), $"{month}/01"));
        Assert.Equal(2, await s.Db.Set<StaffPayRule>().CountAsync(x => x.RemovedAtUtc == null)); // the first design rate is history

        // Mina has a fixed salary, first forgotten and then raised.
        await s.Ok(s.Do(() => new SetStaffPaySalaryRoleCommandHandler(s.Uow, s.Store, s.Writer).Handle(new((byte)Roles.Secretary, true), default)));
        Assert.Equal(s.Secretary.UserId, Assert.Single((await s.Month(month)).NoSalary).UserId);
        foreach (var amount in new[] { 9000m, 9500m })
            await s.Ok(s.Do(() => new SaveStaffPaySalaryCommandHandler(s.Uow, s.Store, s.Writer, s.Me).Handle(new((byte)Roles.Secretary, s.Secretary.UserId, month, amount), default)));

        var first = await s.Month(month);
        Assert.Empty(first.NoSalary);
        Assert.Equal(9500, first.People.Single(x => x.UserId == s.Secretary.UserId).Total);
        var ali = first.People.Single(x => x.UserId == s.Photographer.UserId);
        var share = Assert.Single(ali.Lines);
        Assert.Equal((PayLineKind.Percent, 30m, 600m), (share.Kind, share.Amount, share.Received));
        Assert.Contains(ali.Pending, x => x is { Reason: PayPendingReason.CustomerOwes, Estimate: 45 });
        // Two photographers share the ten percent; reza's own fee stands in place of his half.
        Assert.Equal((PayLineKind.Typed, 700m), first.People.Single(x => x.UserId == s.Second.UserId).Lines.Select(x => (x.Kind, x.Amount)).Single());
        Assert.Contains(first.People.Single(x => x.UserId == s.Designer.UserId).Pending, x => x is { Reason: PayPendingReason.StepNotReached, Estimate: 50 });

        // The set with a count is marked done by itself: it is earned today although the card has not moved.
        s.Db.ChangeTracker.Clear();
        async Task Mark(DateTime? at)
        {
            var id = photos.Single(x => x.SelectCount == 10).Id;
            (await s.Db.Set<ProjectPhoto>().SingleAsync(x => x.Id == id)).DoneAtUtc = at;
            await s.Db.SaveChangesAsync();
            s.Db.ChangeTracker.Clear();
        }
        await Mark(DateTime.UtcNow);
        Assert.Equal(50, (await s.Month(null)).People.Single(x => x.UserId == s.Designer.UserId).Commission);
        await Mark(null);
        Assert.Equal(0, (await s.Month(null)).People.SingleOrDefault(x => x.UserId == s.Designer.UserId)?.Commission ?? 0);

        // The design is finished: one set of photos is paid this month, the other has no count and is filled here.
        s.Db.ChangeTracker.Clear();
        (await s.Db.Set<Project>().SingleAsync(x => x.Id == project.Id)).DesignerStepId = done;
        await s.Db.SaveChangesAsync();
        var now = await s.Month(null);
        Assert.Equal(today[..7], now.Month);
        Assert.Equal(50, now.People.Single(x => x.UserId == s.Designer.UserId).Commission);
        var missing = now.Issues.Single(x => x.Code == PayIssueCode.NoPhotoCount);
        Assert.True(missing.CanFill);
        await s.Ok(s.Do(() => new SetStaffPayQuantityCommandHandler(s.Uow, s.Writer).Handle(new(PaySource.Photo, missing.SourceId, 3), default)));
        Assert.Equal(65, (await s.Month(null)).People.Single(x => x.UserId == s.Designer.UserId).Commission);
        Assert.False((await s.Do(() => new SetStaffPayQuantityCommandHandler(s.Uow, s.Writer).Handle(new(PaySource.Photo, missing.SourceId, 30), default))).Success);

        // An amount by hand, «بدون دستمزد», and back to the rule.
        Task<Result> Amount(PaySource source, long id, long userId, decimal? amount, bool noPay = false)
            => s.Do(() => new SetStaffPayAmountCommandHandler(s.Uow, s.Store, s.Writer, s.Me).Handle(new(source, id, userId, amount, noPay, "توافق"), default));
        var counted = photos.Single(x => x.SelectCount == 10).Id;
        async Task<decimal> Sara() => (await s.Month(null)).People.Single(x => x.UserId == s.Designer.UserId).Commission;
        await s.Ok(Amount(PaySource.Photo, counted, s.Designer.UserId, 200));
        await s.Ok(Amount(PaySource.Photo, counted, s.Designer.UserId, 210));
        Assert.Equal(225, await Sara());
        await s.Ok(Amount(PaySource.Photo, counted, s.Designer.UserId, null, true));
        Assert.Equal(15, await Sara());
        await s.Ok(Amount(PaySource.Photo, counted, s.Designer.UserId, null));
        Assert.Equal(65, await Sara());
        Assert.False((await Amount(PaySource.Photo, counted, s.Photographer.UserId, 1)).Success); // not their work
        await s.Ok(Amount(PaySource.TeamRow, share.SourceId, s.Photographer.UserId, null, true));
        Assert.Equal((PayLineKind.NoPay, 0m), (await s.Month(month)).People.Single(x => x.UserId == s.Photographer.UserId).Lines.Select(x => (x.Kind, x.Amount)).Single());

        var rates = (await new GetStaffPayRatesQueryHandler(s.Uow, s.Store, s.Me).Handle(new(), default)).Data;
        Assert.Equal($"{month}/01", rates.Settings.StartDate);
        Assert.Equal(5, rates.Roles.Single(x => x.RoleId == (byte)Roles.Designer).Cards.Single(x => x.Work == StaffPayWork.Photo).Rules.Single().Rate);
        Assert.Equal(9500, rates.Roles.Single(x => x.RoleId == (byte)Roles.Secretary).People.Single(x => x.UserId == s.Secretary.UserId).Salaries.Single().Amount);
        Assert.NotEmpty(new StaffPayExporter().Export(await s.Month(month)));
    });

    [Fact]
    public Task A_designer_on_the_team_is_paid_the_typed_amount_only_and_never_twice_for_the_design() => RunAsync(async s =>
    {
        var today = StaffPayText.Today();
        var month = ExecutionRules.Day(DateTime.UtcNow.AddDays(-int.Parse(today[8..]) - 5))[..7];
        await s.Ok(s.Do(() => new SaveStaffPaySettingsCommandHandler(s.Uow, s.Store, s.Writer, s.Me).Handle(new($"{month}/01", null, null, null), default)));
        await s.Ok(s.Rule(s.Designer, StaffPayWork.Photo, x => (x.Method, x.Unit, x.Rate) = (StaffPayMethod.PerUnit, StaffPayUnit.SelectedPhoto, 5), $"{month}/01"));
        var row = new ProjectStaff { StaffUserRoleId = s.Designer.Id, Fee = new IranianMoney(0) };
        s.Db.Add(new Project
        {
            Title = "p", Code = "P-2", Description = "", StatusId = s.StatusId, FamilyId = s.FamilyId, ProjectProjectTypes = [new() { ProjectTypeId = s.TypeId }],
            ProjectTimes =
            [
                new()
                {
                    Date = $"{month}/05", Time = TimeSpan.FromHours(10), Duration = 60, LocationId = s.LocationId, HallId = s.HallId, StaffsActive = true, PhotosActive = true,
                    Staffs = [row], Photos = [new() { DesignerId = s.Designer.UserId, SelectCount = 10, DoneAtUtc = DateTime.UtcNow.AddDays(-int.Parse(today[8..]) - 1) }]
                }
            ]
        });
        await s.Db.SaveChangesAsync();

        // Only there for the SMS of the ceremony: the design is paid once, and nobody is asked for a rate of being there.
        var sara = await s.Month(month);
        Assert.Equal((StaffPayWork.Photo, 50m), sara.People.Single().Lines.Select(x => (x.Work, x.Amount)).Single());
        Assert.Empty(sara.Issues);

        // An amount typed in the project is paid besides the design.
        s.Db.ChangeTracker.Clear();
        (await s.Db.Set<ProjectStaff>().SingleAsync(x => x.Id == row.Id)).Fee = new IranianMoney(300);
        await s.Db.SaveChangesAsync();
        Assert.Equal([(StaffPayWork.Time, 300m), (StaffPayWork.Photo, 50m)],
            (await s.Month(month)).People.Single().Lines.OrderBy(x => x.Work).Select(x => (x.Work, x.Amount)));
    });

    [Fact]
    public Task A_designer_saves_a_project_without_seeing_or_changing_the_fees() => RunAsync(async s =>
    {
        var notifications = new ProjectNotifications(s.Uow);
        var access = new ProjectAccessService(s.Uow, s.Me);
        ProjectBeneficiaryModel Member(UserRole of, decimal? fee, bool? noPay = null, long? id = null)
            => new() { Id = id, Beneficiary = new() { Id = of.UserId }, Role = new() { Id = of.RoleId }, Fee = fee, NoPay = noPay };
        ProjectAlbumItemModel Album(long? id, int sheets) => new() { Id = id, Designer = new() { Id = s.Designer.UserId }, SheetCount = sheets };
        ProjectTimeModel Time(long? id, List<ProjectAlbumItemModel> albums, params ProjectBeneficiaryModel[] team) => new()
        {
            Id = id, Date = "1405/09/10", Time = "10:00", Location = new() { Id = s.LocationId }, Hall = new() { Id = s.HallId }, StaffsActive = true, AlbumActive = true,
            Team = [.. team], RemovedTeamIds = [], Equipments = [], Photos = [], Videos = [], Albums = albums
        };
        s.Db.ChangeTracker.Clear();
        var project = await new CreateProjectCommandHandler(s.Uow, new Toman(), new NoEvents(), s.Me, access, notifications, s.Me).Handle(new CreateProjectCommand
        {
            ProjectCode = "T-1", ProjectTypeIds = [s.TypeId], FamilyId = s.FamilyId, Description = "",
            ProjectTimes = [Time(null, [Album(null, 20)], Member(s.Photographer, 900), Member(s.Second, 0, true), Member(s.Designer, 50))]
        }, default);
        Assert.True(project.Success, project.Message);

        async Task<(long TimeId, Dictionary<long, (long Id, decimal Fee, bool NoPay)> Team, long AlbumId, int? Sheets)> Stored()
        {
            s.Db.ChangeTracker.Clear();
            var time = await s.Db.Set<ProjectTime>().AsNoTracking().Include(x => x.Staffs).Include(x => x.Albums).SingleAsync(x => x.ProjectId == project.Data);
            var album = Assert.Single(time.Albums);
            return (time.Id, time.Staffs.ToDictionary(x => x.StaffUserRoleId, x => (x.Id, x.Fee.Amount, x.NoPay)), album.Id, album.PageCount);
        }
        async Task Save(ProjectTimeModel time)
        {
            s.Db.ChangeTracker.Clear();
            var saved = await new UpdateProjectCommandHandler(s.Uow, new Toman(), s.Me, new NoEvents(), access, notifications).Handle(new UpdateProjectCommand
            { Id = project.Data, ProjectCode = "T-1", ProjectTypeIds = [s.TypeId], FamilyId = s.FamilyId, Description = "", ProjectTimes = [time] }, default);
            Assert.True(saved.Success, saved.Message);
        }
        var before = await Stored();
        Assert.Equal((900m, true), (before.Team[s.Photographer.Id].Fee, before.Team[s.Second.Id].NoPay));

        async Task<List<ProjectBeneficiaryModel>> Shown()
        {
            s.Db.ChangeTracker.Clear();
            var get = await new GetProjectQueryHandler(s.Uow, new SettingRepo(s.Uow, null!), s.Me).Handle(new(project.Data), default);
            Assert.True(get.Success, get.Message);
            return get.Data.ProjectTimes.Single().Team;
        }
        Assert.Contains(await Shown(), x => x.Fee == 900);

        (s.Me.Role, s.Me.UserId) = (Roles.Designer, s.Designer.UserId);
        Assert.All(await Shown(), x => Assert.True(x.Fee == null && x.NoPay == null));

        // The designer types fees through the API anyway and changes the album.
        await Save(Time(before.TimeId, [Album(before.AlbumId, 24)], Member(s.Photographer, 1, true, before.Team[s.Photographer.Id].Id),
            Member(s.Second, 5000, false, before.Team[s.Second.Id].Id), Member(s.Designer, 99999, false, before.Team[s.Designer.Id].Id)));
        var after = await Stored();
        Assert.Equal(before.Team, after.Team);
        Assert.Equal((before.AlbumId, 24), (after.AlbumId, after.Sheets)); // the same album, so its pay stays with it

        // A page cached before the album had an id.
        await Save(Time(before.TimeId, [Album(null, 24)], Member(s.Photographer, null, null, before.Team[s.Photographer.Id].Id),
            Member(s.Second, null, null, before.Team[s.Second.Id].Id), Member(s.Designer, null, null, before.Team[s.Designer.Id].Id)));
        Assert.Equal((before.AlbumId, before.Team[s.Photographer.Id]), ((await Stored()).AlbumId, (await Stored()).Team[s.Photographer.Id]));
    });
}
