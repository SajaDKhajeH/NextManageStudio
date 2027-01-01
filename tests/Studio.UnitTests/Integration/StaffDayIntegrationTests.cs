using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Flows;
using Studio.Application.Features.Invoices.Commands.CreateInvoice;
using Studio.Application.Features.Invoices.Commands.UpdateInvoice;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.StaffDay;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.StaffWork;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// «کار پرسنل» against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied): the real handlers leave
/// the values before and after, and every query of the day runs. Everything is rolled back.
/// </summary>
public class StaffDayIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Caller : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId => 0;
        public Roles Role { get; set; } = Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
    }

    private sealed class NoEvents : IDomainEventDispatcher
    {
        public Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class Toman : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default) => Task.FromResult((TResponse)(object)"1");
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task The_day_shows_work_sign_in_and_the_values_before_and_after()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var (user, tenant, flows, ct) = (new Caller { UserId = 1 }, new Tenant(), new FlowScope(), CancellationToken.None);
        await using var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            user, TestStudioDbContext.NoTenantService, flowScope: flows);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(ct);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("day test", "09120000000", $"day-{Guid.NewGuid():N}"[..20] + ".test", "day test", ""), ct);
            Assert.True(created.Success, created.Message);
            tenant.Id = created.Data.TenantId;
            uow.UseTenant(tenant.Id);
            var adminId = (await db.Set<User>().SingleAsync(x => x.UserName == "admin")).Id;
            user.UserId = adminId;

            Item NewItem(Categories category, string title) => new() { CategoryId = (short)category, Title = title, Active = true };
            UserRole Person(string name, Roles role) => new()
                { RoleId = (byte)role, Active = true, User = new User { FirstName = name, LastName = "تست", UserName = name, Password = "x", Active = true } };
            var (location, hall, otherHall, expense, topic) = (NewItem(Categories.Location, "شعبه"), NewItem(Categories.Hall, "سالن ۱"), NewItem(Categories.Hall, "سالن ۲"),
                NewItem(Categories.ExpenseType, "دکور"), NewItem(Categories.ProjectType, "نوزاد"));
            var (secretary, photographer, designer, absent) = (Person("منشی", Roles.Secretary), Person("عکاس", Roles.Photographer), Person("طراح", Roles.Designer), Person("غایب", Roles.Editor));
            var father = new Person { FirstName = "علی", LastName = "رضایی", Mobile = "09121111111" };
            var family = new Family { Title = "خانواده رضایی", Active = true, Address = "", Father = father };
            var product = new Product { Title = "آلبوم", SalePrice = 100, Group = NewItem(Categories.ProductGroup, "گروه") };
            db.AddRange(location, hall, otherHall, expense, topic, secretary, photographer, designer, absent, family, product);
            await db.SaveChangesAsync();

            // From here on the secretary works.
            user.UserId = secretary.UserId;
            user.Role = Roles.Secretary;
            var day = new StaffDayScope(Studio.Application.Features.Alerts.AlertTime.ToTehran(DateTime.UtcNow).Date);
            db.Add(new LoginAuditLog { TenantId = tenant.Id, UserId = secretary.UserId, OccurredAtUtc = DateTime.UtcNow, Outcome = LoginOutcomes.Succeeded, AttemptedIdentifier = "s" });
            db.Add(new UserSession
            {
                TenantId = tenant.Id, Sid = Guid.NewGuid(), UserId = designer.UserId, UserRoleId = designer.Id, RefreshKeyHash = Guid.NewGuid().ToString("N"), RefreshTokenHash = "h",
                CreatedUtc = day.FromUtc.AddHours(-5), LastSeenUtc = DateTime.UtcNow, IdleExpiresUtc = DateTime.UtcNow, AbsoluteExpiresUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var (toman, events, notifications, access) = (new Toman(), new NoEvents(), new ProjectNotifications(uow), new ProjectAccessService(uow, user));
            ProjectBeneficiaryModel Member(UserRole of, decimal fee, long? id = null) => new() { Id = id, Beneficiary = new() { Id = of.UserId }, Role = new() { Id = of.RoleId }, Fee = fee };
            ProjectTimeModel Time(long? id, string clock, long hallId, params ProjectBeneficiaryModel[] team) => new()
            {
                Id = id, Date = day.Date, Time = clock, Location = new() { Id = location.Id }, Hall = new() { Id = hallId }, StaffsActive = true, Team = [.. team],
                Equipments = [], Photos = [], Videos = [], Albums = []
            };
            db.ChangeTracker.Clear();
            var project = await new CreateProjectCommandHandler(uow, toman, events, tenant, access, notifications, user).Handle(new CreateProjectCommand
                { ProjectCode = "D-1", ProjectTypeIds = [topic.Id], FamilyId = family.Id, Description = "", ProjectTimes = [Time(null, "10:00", hall.Id, Member(photographer, 100))] }, ct);
            Assert.True(project.Success, project.Message);
            Assert.Empty(await db.Set<StaffEdit>().ToListAsync()); // creating is not editing

            db.ChangeTracker.Clear();
            var time = await db.Set<ProjectTime>().AsNoTracking().Include(x => x.Staffs).SingleAsync(x => x.ProjectId == project.Data);
            async Task SaveProject(string clock, long hallId, decimal fee)
            {
                db.ChangeTracker.Clear();
                var saved = await new UpdateProjectCommandHandler(uow, toman, user, events, access, notifications).Handle(new UpdateProjectCommand
                {
                    Id = project.Data, ProjectCode = "D-1", ProjectTypeIds = [topic.Id], FamilyId = family.Id, Description = "",
                    ProjectTimes = [Time(time.Id, clock, hallId, Member(photographer, fee, time.Staffs.Single().Id))]
                }, ct);
                Assert.True(saved.Success, saved.Message);
            }
            await SaveProject("10:00", hall.Id, 100);
            Assert.Empty(await db.Set<StaffEdit>().ToListAsync()); // saving without a change is not editing
            await SaveProject("11:00", otherHall.Id, 250);

            var invoiceId = (await new CreateInvoiceCommandHandler(uow, events, toman, user, tenant).Handle(new CreateInvoiceCommand
                { FamilyId = family.Id, Date = day.Date, DetailCount = 1, InvoiceDetails = [new(product.Id, 1000, 2, "", 0)] }, ct)).Data;
            db.ChangeTracker.Clear();
            user.Role = Roles.Admin; // a discount without a limit
            var updated = await new UpdateInvoiceCommandHandler(uow, events, toman, user, tenant).Handle(new UpdateInvoiceCommand
                { Id = invoiceId, FamilyId = family.Id, Date = day.Date, DetailCount = 1, DiscountPrice = 500, InvoiceDetails = [new(product.Id, 1000, 3, "", 0)] }, ct);
            Assert.True(updated.Success, updated.Message);

            db.ChangeTracker.Clear();
            var payType = await db.Set<Item>().FirstAsync(x => x.CategoryId == (short)Categories.PayType);
            var cost = new Cost { ExpenseTypeId = expense.Id, Price = 800, Date = day.Date, PayTypeId = payType.Id, PayFromId = adminId, Description = "", TrackingCode = "" };
            db.Add(cost);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            db.Remove(await db.Set<Cost>().SingleAsync(x => x.Id == cost.Id));
            await db.SaveChangesAsync();

            db.ChangeTracker.Clear();
            var person = await db.Set<Person>().SingleAsync(x => x.Id == father.Id);
            person.Mobile = "09122222222";
            await db.SaveChangesAsync();

            // Moving an appointment takes the team off and puts the shift's on: for the same person only the wage has changed.
            db.ChangeTracker.Clear();
            await db.Set<StaffEdit>().Where(x => x.Subject == StaffEditSubject.Project).ExecuteUpdateAsync(x => x.SetProperty(e => e.AtUtc, e => e.AtUtc.AddMinutes(-2)));
            var moved = await db.Set<ProjectTime>().Include(x => x.Staffs).SingleAsync(x => x.Id == time.Id);
            moved.Staffs.Remove(moved.Staffs.Single());
            moved.Staffs.Add(new ProjectStaff { StaffUserRoleId = photographer.Id });
            await db.SaveChangesAsync();
            var wage = Assert.Single((await db.Set<StaffEdit>().AsNoTracking().Include(x => x.Fields).OrderBy(x => x.Id).LastAsync()).Fields);
            Assert.Equal((250m, 0m), (wage.FromAmount, wage.ToAmount));
            Assert.Contains("عکاس تست", wage.Label);

            // A flow changes something as a result of the secretary's move: not their work.
            db.ChangeTracker.Clear();
            flows.Running = true;
            (await db.Set<Project>().SingleAsync(x => x.Id == project.Data)).IsForce = true;
            await db.SaveChangesAsync();
            flows.Running = false;
            db.ChangeTracker.Clear();

            user.Role = Roles.Secretary;
            var handler = new GetStaffDayQueryHandler(new StaffDayReader(db), uow, user, tenant);
            Assert.False((await handler.Handle(new GetStaffDayQuery(), ct)).Success);
            (user.UserId, user.Role) = (adminId, Roles.Admin);
            var result = await handler.Handle(new GetStaffDayQuery(), ct);
            Assert.True(result.Success, result.Message);
            var data = result.Data;
            var text = System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

            var card = data.People.Single(x => x.Id == secretary.UserId);
            Assert.NotNull(card.SignIn);
            List<(string Title, string Changes)> edits = card.Items.Where(x => x.Kind is "edit" or "delete")
                .Select(x => (x.Title, string.Join(" | ", x.Changes.Select(c => $"{c.Label}: {c.From} > {c.To}")))).ToList();
            Assert.Equal(5, edits.Count);
            edits.RemoveAt(0); // the wage above
            Assert.Equal("اطلاعات مشتری را ویرایش کرد", edits[0].Title);
            Assert.Equal("موبایل (پدر): 09121111111 > 09122222222", edits[0].Changes);
            Assert.Equal("هزینه دکور را حذف کرد", edits[1].Title);
            Assert.Contains("800 تومان", card.Items.Single(x => x.Kind == "delete").Detail);
            Assert.Contains("قلم آلبوم: 2 عدد، 2,000 تومان > 3 عدد، 3,000 تومان", edits[2].Changes);
            Assert.Contains("تخفیف: 0 تومان > 500 تومان", edits[2].Changes);
            Assert.Contains("مبلغ نهایی: 2,000 تومان > 2,500 تومان", edits[2].Changes);
            Assert.Equal("پروژه D-1 را ویرایش کرد", edits[3].Title);
            Assert.Contains($"ساعت ({day.Date} 10:00): 10:00 > 11:00", edits[3].Changes);
            Assert.Contains($"سالن ({day.Date} 10:00): سالن ۱ > سالن ۲", edits[3].Changes);
            Assert.Contains("100 تومان > 250 تومان", edits[3].Changes);
            Assert.True(card.Items.Count(x => x.Key == "project") == 1 && card.Items.All(x => x.Key != "step"), text);
            Assert.Contains(card.Items, x => x.Key == "invoice" && x.Detail == "2,500 تومان");

            var shoot = data.People.Single(x => x.Id == photographer.UserId);
            Assert.Equal(("11:00", "plan"), (shoot.Items.Single().Time, shoot.Items.Single().Kind));
            Assert.Null(shoot.LastAt);
            Assert.Equal(day.FromUtc.AddHours(-5).AddHours(3.5).ToShamsi(), data.People.Single(x => x.Id == designer.UserId).OpenSince);
            Assert.Contains(data.Absent, x => x.Id == absent.UserId && x.LastSignIn == null);
            Assert.Equal(5, data.Totals.Edits);

            // A day without anything still answers.
            var old = await handler.Handle(new GetStaffDayQuery(day.Day.AddDays(-30).ToShamsi()), ct);
            Assert.True(old.Success && old.Data.People.Count == 0 && old.Data.Next != null, old.Message);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
