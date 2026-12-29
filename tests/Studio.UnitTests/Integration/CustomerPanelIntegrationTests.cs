using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerPanel;
using Studio.Application.Features.Projects.Queries.GetCustomerProjects;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.Tags;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The customer panel and its sessions against a real SQL Server (query translation, the new table). Opt-in
/// (<c>STUDIO_INTEGRATION_DB</c>); everything runs in a transaction that is rolled back.
/// </summary>
public class CustomerPanelIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Customer(long personId) : ICurrentUserService
    {
        public long UserId => personId;
        public long UserRoleId => 0;
        public Roles Role => default;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("");
    }

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }

    private const string StaffTag = "برچسب داخلی";

    internal static StudioDbContext Db() => new(
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
        TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);

    /// <summary>A studio with one customer: appointments, a project with photos, an invoice and a payment. Owes 6,000.</summary>
    internal static async Task<(int TenantId, long FatherId, long FamilyId)> SeedAsync(StudioDbContext db, StudioUnitOfWork uow, string domain)
    {
        var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
            new CreateTenantCommand("panel test", "09120000000", domain, "آتلیه نمونه", ""), default);
        Assert.True(created.Success, created.Message);
        var tenantId = created.Data.TenantId;
        uow.UseTenant(tenantId);

        var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
        Item NewItem(Categories category, string title) => new() { CategoryId = (short)category, Title = title, Active = true, CreatedById = admin.Id };
        Person NewPerson(string first, string mobile) => new() { FirstName = first, LastName = "احمدی", Mobile = mobile, CreatedById = admin.Id };
        var (branch, hall, topic) = (NewItem(Categories.Location, "شعبه یک"), NewItem(Categories.Hall, "سالن آبی"), NewItem(Categories.ProjectType, "نوزاد"));
        var family = new Family { Title = "خانواده احمدی", Active = true, Address = "", CreatedById = admin.Id,
            Father = NewPerson("علی", "09121234567"), Mother = NewPerson("نگار", "09121234568") };
        db.AddRange(branch, hall, topic, family);
        await db.SaveChangesAsync();

        string Day(int offset) => DateTime.Now.AddDays(offset).ToShamsi();
        Schedule NewSchedule(int offset, bool deposit = false, bool canceled = false) => new()
        {
            FamilyId = family.Id, Date = Day(offset), MiladiDate = DateTime.Now.Date.AddDays(offset), Time = new TimeSpan(16, 30, 0), EndTime = new TimeSpan(18, 0, 0),
            Duration = 90, LocationId = branch.Id, HallId = hall.Id, PhotoTopicId = topic.Id, RequiredGetDeposit = deposit, IsCanceled = canceled, Description = "یادداشت داخلی", CreatedById = admin.Id
        };
        db.AddRange(NewSchedule(5), NewSchedule(20, deposit: true), NewSchedule(-30), NewSchedule(-60, canceled: true));
        db.Add(new LocationProfile { ItemId = branch.Id, City = "تهران", Address = "خیابان نمونه، پلاک ۱۲" });

        var status = await db.Set<ProjectStatus>().FirstAsync(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking);
        var project = new Project
        {
            FamilyId = family.Id, Title = "پروژه نوزاد", Code = "P-100", StatusId = status.Id, CreatedById = admin.Id,
            ProjectTimes =
            [
                new ProjectTime
                {
                    Date = Day(-30), Time = new TimeSpan(10, 0, 0), LocationId = branch.Id, HallId = hall.Id, PhotosActive = true, CreatedById = admin.Id,
                    Photos = [new ProjectPhoto { DeliveryDate = Day(15), SheetUrl = "sheet-1.jpg", Codes = ["0012"], CreatedById = admin.Id }]
                }
            ]
        };
        db.Add(project);
        await db.SaveChangesAsync();
        db.Add(new ProjectProjectType { ProjectId = project.Id, ProjectTypeId = topic.Id, CreatedById = admin.Id });

        var invoice = new Invoice { Guid = Guid.NewGuid(), FamilyId = family.Id, InvoiceNumber = 1001, Date = Day(-20), DateMiladi = DateTime.Now.AddDays(-20),
            SumPrice = 10_000, ProjectId = project.Id, CreatedById = admin.Id };
        db.Add(invoice);
        await db.SaveChangesAsync();
        Transaction NewRow(PayRegards regard, decimal bed, decimal bes, long? invoiceId) => new()
        {
            FamilyId = family.Id, PayRegard = regard, BedPrice = bed, BesPrice = bes, InvoiceId = invoiceId, ProjectId = project.Id, Date = Day(-20),
            MiladiDate = DateTime.Now.AddDays(-20), Description = "یادداشت داخلی", PriceUnit = "", CreatedById = admin.Id
        };
        var payment = NewRow(PayRegards.CustomerPay, 0, 4_000, null);
        db.AddRange(NewRow(PayRegards.InvoicePrice, 10_000, 0, invoice.Id), payment);
        await db.SaveChangesAsync();
        db.Add(new FamilyTag { FamilyId = family.Id, Tag = new Tag { Title = StaffTag, CreatedById = admin.Id,
            Group = new TagGroup { Title = StaffTag, CreatedById = admin.Id } } });
        db.Add(new PaymentAllocation { PaymentId = payment.Id, InvoiceId = invoice.Id, Amount = 4_000, CreatedById = admin.Id });
        await db.SaveChangesAsync();
        return (tenantId, family.FatherId!.Value, family.Id);
    }

    [Fact]
    public async Task The_panel_runs_on_sql_server_and_shows_only_the_customers_own_data()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = Db();
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var (tenantId, father, _) = await SeedAsync(db, uow, $"pnl-{Guid.NewGuid():N}"[..20] + ".test");
            GetCustomerPanelQueryHandler Handler(long person) => new(uow, new Customer(person), new Tenant(tenantId), TimeProvider.System);

            var result = await Handler(father).Handle(new GetCustomerPanelQuery(), default);

            Assert.True(result.Success, result.Message);
            var panel = result.Data;
            Assert.Equal(("علی احمدی", 6_000L, 0L), (panel.CustomerName, panel.Debt, panel.Credit));
            Assert.Equal(["confirmed", "awaitingDeposit", "past", "canceled"], panel.Appointments.Select(x => x.State));
            Assert.Equal(("16:30", "شعبه یک", "تهران"), (panel.Appointments[0].Time, panel.Appointments[0].Branch, panel.Appointments[0].City));
            var project = Assert.Single(panel.Projects);
            Assert.Equal(("نوزاد", "active", 6_000L, 1), (project.Title, project.State, project.Balance, project.PhotoCount));
            Assert.Equal(DateTime.Now.AddDays(15).ToShamsi(), project.DeliveryDate);
            Assert.Equal((10_000L, 4_000L, 6_000L), panel.Invoices.Select(x => (x.Payable, x.Paid, x.Balance)).Single());
            Assert.Equal(4_000, Assert.Single(panel.Payments).Amount);

            Assert.False((await Handler(long.MaxValue).Handle(new GetCustomerPanelQuery(), default)).Success);

            var gallery = await new GetCustomerProjectsQueryHandler(new Customer(father), uow, new SettingRepo(uow, null!))
                .Handle(new GetCustomerProjectsQuery(), default);
            Assert.Equal("0012", gallery.Data.Projects.Single().Pictures.Single().Codes);

            // The customer's browser never receives the studio's tags or notes, not even unseen in the response.
            var options = new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
            foreach (var response in new[] { System.Text.Json.JsonSerializer.Serialize(panel, options), System.Text.Json.JsonSerializer.Serialize(gallery.Data, options) })
            {
                Assert.DoesNotContain(StaffTag, response);
                Assert.DoesNotContain("یادداشت داخلی", response);
            }
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }

    [Fact]
    public async Task A_session_ends_on_logout_expiry_or_a_changed_mobile_and_stays_in_its_studio()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        await using var db = Db();
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var (tenantId, father, _) = await SeedAsync(db, uow, $"pnl-{Guid.NewGuid():N}"[..20] + ".test");
            var store = new CustomerSessionStore(db);
            var now = DateTime.UtcNow;
            CustomerSession Session() => new() { Sid = Guid.NewGuid(), PersonId = father, Mobile = "09121234567", CreatedUtc = now, ExpiresUtc = now.AddMinutes(30) };
            var (first, second) = (Session(), Session());
            await store.StartAsync(first, default);
            await store.StartAsync(second, default); // a second device does not sign the first one out

            Assert.True(await store.IsValidAsync(father, first.Sid, now, default));
            Assert.False(await store.IsValidAsync(father + 1, first.Sid, now, default));
            Assert.False(await store.IsValidAsync(father, first.Sid, now.AddMinutes(31), default));

            await store.RevokeAsync(father, first.Sid, now, default);
            Assert.False(await store.IsValidAsync(father, first.Sid, now, default));
            Assert.True(await store.IsValidAsync(father, second.Sid, now, default));

            uow.UseTenant(tenantId + 1);
            Assert.False(await store.IsValidAsync(father, second.Sid, now, default));
            uow.UseTenant(tenantId);

            await store.StartAsync(Session(), default); // cleans up the ended one
            Assert.Equal(2, await db.Set<CustomerSession>().CountAsync(x => x.PersonId == father));

            await db.Set<Person>().Where(x => x.Id == father).ExecuteUpdateAsync(s => s.SetProperty(x => x.Mobile, "09350000000"));
            Assert.False(await store.IsValidAsync(father, second.Sid, now, default));
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
