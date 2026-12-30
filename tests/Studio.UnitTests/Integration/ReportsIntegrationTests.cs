using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Reports;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Export;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Management reports against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Creates a
/// throw-away tenant, seeds a small hand-computable data set inside the test's own transaction and rolls it back, so
/// nothing is left behind. Proves that every query translates, that a figure agrees with its list, and tenant isolation.
/// </summary>
public class ReportsIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Year = 1405;

    private sealed class FixedTenant(int id) : ICurrentTenantService
    {
        public int TenantId { get; set; } = id;
        public TenantContext CurrentTenant => new() { TenantId = TenantId };
    }

    [Fact]
    public async Task Every_figure_and_the_list_behind_it_are_right()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var hasher = new Pbkdf2PasswordHasher();

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("reports test", "09120000000", $"rep-{Guid.NewGuid():N}"[..20] + ".test", "reports test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);

            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var seeded = await Seed(db, tenantId, admin);

            var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenantId, default);
            var tenant = new FixedTenant(tenantId);
            var reports = new ReportBuilder(new ReportReader(db), new StaffPayStore(db), uow, tenant);
            var scope = new ReportScope(new ReportPeriod("1405/02/01", "1405/02/31"), null);
            var ask = new ReportAsk(scope, new ReportPeriod("1405/01/01", "1405/01/31"));
            Task<ReportRowsDto> List(ReportList list, string? key = null, string? search = null, ReportScope? of = null, int take = 50)
                => reports.ListAsync(new ReportListRequest(list, of ?? scope, key, search, 0, take), default);

            // ---------------------------------------------------------------- finance
            var finance = await reports.FinanceAsync(ask, default);
            Assert.Equal((1800, 3, 100), (finance.Money.Sales.Value, finance.Money.SalesCount, finance.Money.Tax)); // 1000-100, 500, 400; the archived one is out
            Assert.Equal((300, 40, 1080, -820), (finance.Money.Received.Value, finance.Money.Refunds.Value, finance.Money.Expenses.Value, finance.Money.Net.Value));
            Assert.Equal(0, finance.Money.Sales.Previous);
            Assert.Equal(("نقدی", 300), (finance.Methods.Single().Label, finance.Methods.Single().Value));
            Assert.Equal(["اجاره", "تجهیزات"], finance.ExpenseTypes.Select(x => x.Label));
            Assert.Equal((1, 1040), (finance.DebtorCount, finance.DebtSum));
            Assert.Equal([(1, 70), (1, 100), (0, 0), (1, 50)], finance.Cheques.Select(x => (x.Count, (int)x.Sum)));

            var sales = await List(ReportList.Sales);
            Assert.Equal((3, 1800), (sales.Total, sales.Sum));
            Assert.Equal((3, 1800, 1), await Shape(List(ReportList.Sales, take: 1)));
            Assert.Equal((1, 500, 1), await Shape(List(ReportList.Sales, search: "۱۰۰۲")));
            Assert.Equal((2, 1300, 2), await Shape(List(ReportList.Sales, search: "الف")));
            Assert.Equal((1, 500, 1), await Shape(List(ReportList.Sales, "none")));
            Assert.Equal((1, 300, 1), await Shape(List(ReportList.Receipts, finance.Methods[0].Key)));
            Assert.Equal((0, 0, 0), await Shape(List(ReportList.Receipts, "online")));
            Assert.Equal((1, 40, 1), await Shape(List(ReportList.Refunds)));
            Assert.Equal((1, 1000, 1), await Shape(List(ReportList.Expenses, seeded.RentTypeId.ToString())));
            Assert.Contains("پروژهٔ خانواده الف", (await List(ReportList.Expenses)).Items.Single(x => x.ProjectId != null).Detail);
            Assert.Equal("1405/05/05", (await List(ReportList.Debtors)).Items.Single().Date);
            Assert.Equal((1, 100, 1), await Shape(List(ReportList.Cheques, "late")));

            // ---------------------------------------------------------------- projects and profit
            var projects = await reports.ProjectsAsync(ask, default);
            Assert.Equal((4, 1, 2, 1), (projects.New.Value, projects.Finished.Value, projects.Active, projects.Failed.Value));
            Assert.Equal(1, projects.WithoutProject);
            Assert.Null(projects.WagesFrom);
            var p1 = projects.Projects.Single(x => x.Code == "9001");
            Assert.Equal((900, 330, 570, true, "تست-ماهور"), (p1.Invoiced, p1.Costs, p1.Profit, p1.Complete, p1.Type)); // wage 200, equipment 50, expense 80
            var p3 = projects.Projects.Single(x => x.Code == "9003");
            Assert.Equal((400, 0, false), (p3.Invoiced, p3.Costs, p3.Complete)); // an album without its printing cost
            Assert.Equal((2, 1300, 200, 50, 80, 970), (projects.Total.Count, projects.Total.Invoiced, projects.Total.Wages, projects.Total.Equipment, projects.Total.Expenses, projects.Total.Profit));
            Assert.Equal(970, projects.Profit.Value);
            Assert.Equal((1, 1), (projects.IncompleteProjects, (await List(ReportList.IncompleteProjects)).Total));
            var detail = await reports.ProfitDetailAsync(p1.Id, default);
            Assert.Equal((3, 570), (detail.Lines.Count, detail.Profit));
            Assert.Contains("سارا", detail.Lines.Single(x => x.Kind == ProjectProfit.Wage).Detail);
            Assert.Null(await reports.ProfitDetailAsync(-1, default));

            // The photo of p1 waits, the album of p3 (finished) does not; the film of p2 has reached the last step of its board.
            Assert.Equal(("عکس، کد 9001", "1405/03/15"), (projects.Overdue.Single().Detail, projects.Overdue.Single().Date));
            Assert.Equal((2, 1), (projects.Returns.Single(x => x.Label == "عکس").Returns, projects.Returns.Single(x => x.Label == "عکس").Corrections));
            Assert.Equal("سارا طراح", projects.RecentReturns[0].Person);
            Assert.Equal(ReportRules.NotSet, projects.FailReasons.Single().Label);
            Assert.Equal(1, (await List(ReportList.FinishedProjects)).Total);
            Assert.Equal(1, (await List(ReportList.FailedProjects, "none")).Total);
            Assert.Equal(4, (await List(ReportList.NewProjects)).Total);
            Assert.Equal(2, (await List(ReportList.ActiveProjects)).Total);
            Assert.Equal(1, (await List(ReportList.ActiveProjects, search: "9001")).Total);
            Assert.Equal(1, (await List(ReportList.Overdue, "1")).Total);
            Assert.Equal(0, (await List(ReportList.Overdue, "3")).Total);

            // ---------------------------------------------------------------- appointments
            var appointments = await reports.AppointmentsAsync(ask, default);
            Assert.Equal((2, 0, 90, 480, 1, 3), (appointments.Done.Value, appointments.Remaining, appointments.BusyMinutes.Value, appointments.WorkMinutes, appointments.Canceled.Value, appointments.All));
            var hall = appointments.Halls.Single();
            Assert.Equal(("سالن A", 2, 90, 480), (hall.Title, hall.Count, hall.BusyMinutes, hall.WorkMinutes));
            Assert.Equal(1, appointments.CancelCauses.Single().Count);
            Assert.Equal(2, appointments.Methods.Single().Count);
            Assert.Equal(2, (await List(ReportList.Appointments, hall.Key)).Total);
            Assert.Equal("1405/02/04 10:30", (await List(ReportList.Appointments)).Items[0].Date);
            Assert.Equal(1, (await List(ReportList.CanceledAppointments, "none")).Total);
            Assert.Equal(0, (await List(ReportList.RemainingAppointments)).Total);
            var all = scope with { Period = new ReportPeriod(ReportRules.Today(), ReportRules.Today()) };
            Assert.Equal(2, (await List(ReportList.NewCustomers, of: all)).Total);

            // ---------------------------------------------------------------- staff
            var staff = await reports.StaffAsync(ask, default);
            var designer = staff.People.Single(x => x.Name == "سارا طراح");
            Assert.Equal((1, 0, 1, 1, 1, 2, 1), (designer.Times, designer.Photos, designer.Albums, designer.Films, designer.Overdue, designer.Returns, designer.Corrections));
            Assert.Equal(3, (await List(ReportList.PersonWorks, designer.UserId.ToString())).Total);
            Assert.Equal(1, (await List(ReportList.PersonOverdue, designer.UserId.ToString())).Total);
            Assert.Equal(2, (await List(ReportList.PersonReturns, designer.UserId.ToString())).Total);

            // ---------------------------------------------------------------- summary, locations, options, Excel
            var summary = await reports.SummaryAsync(ask, default);
            Assert.Equal(["1404/09", "1404/10", "1404/11", "1404/12", "1405/01", "1405/02"], summary.Months.Select(x => x.Month));
            Assert.Equal((1800, 300), (summary.Months[^1].Sales, summary.Months[^1].Received));
            Assert.Equal((970, 1, 1, 100, 2, 1), (summary.Profit.Value, summary.IncompleteProjects, summary.OverdueChequeCount, summary.OverdueChequeSum, summary.Returns, summary.Corrections));

            // p1 alone was shot at the other location
            var there = new ReportAsk(scope with { LocationId = seeded.LocationId }, null);
            var ofLocation = await reports.SummaryAsync(there, default);
            Assert.Equal((900, 300, 80, 1, null), (ofLocation.Money.Sales.Value, ofLocation.Money.Received.Value, ofLocation.Money.Expenses.Value, (int)ofLocation.NewProjects.Value, ofLocation.Money.Sales.Previous));
            foreach (var list in Enum.GetValues<ReportList>())
                Assert.NotNull(await List(list, of: there.Scope));
            await reports.ProjectsAsync(there, default);
            await reports.AppointmentsAsync(there, default);
            await reports.StaffAsync(there, default);

            var options = await reports.OptionsAsync(default);
            Assert.Equal(Year, options.FirstYear);
            Assert.Contains(options.Locations, x => x.Id == seeded.LocationId);
            foreach (var section in Enum.GetValues<ReportSection>())
            {
                var file = await new ExportReportQueryHandler(reports, new ReportExporter()).Handle(new ExportReportQuery { From = "1405/02/01", To = "1405/02/31", Section = section, Compare = ReportCompare.Previous }, default);
                Assert.True(file.Success && file.Data.Length > 2000);
            }
            Assert.Equal(isToman ? "تومان" : "ریال", summary.Header.Currency);

            // ---------------------------------------------------------------- tenant isolation
            var other = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("other", "09120000001", $"oth-{Guid.NewGuid():N}"[..20] + ".test", "other", ""), default);
            Assert.True(other.Success, other.Message);
            uow.UseTenant(other.Data.TenantId);
            tenant.TenantId = other.Data.TenantId;
            foreach (var list in Enum.GetValues<ReportList>())
                Assert.Equal(0, (await List(list, key: list is ReportList.PersonWorks or ReportList.PersonOverdue or ReportList.PersonReturns ? designer.UserId.ToString() : null)).Total);
            Assert.Null(await reports.ProfitDetailAsync(p1.Id, default));
            Assert.Empty((await reports.StaffAsync(ask, default)).People);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }

    private static async Task<(int Total, decimal Sum, int Rows)> Shape(Task<ReportRowsDto> list)
    {
        var rows = await list;
        return (rows.Total, rows.Sum, rows.Items.Count);
    }

    private sealed record Seeded(long RentTypeId, long LocationId);

    private static DateTime G(string jalali) => jalali.ToMiladi().AddHours(10);

    private static async Task<Seeded> Seed(StudioDbContext db, int tenantId, User admin)
    {
        long adminId = admin.Id;
        Item NewItem(Categories category, string title) => new()
        {
            CategoryId = (short)category,
            Title = title,
            Active = true,
            CreatedById = adminId
        };

        var projectType = NewItem(Categories.ProjectType, "تست-ماهور");
        var cash = NewItem(Categories.PayType, "نقدی");
        var card = NewItem(Categories.PayType, "کارت");
        var rent = NewItem(Categories.ExpenseType, "اجاره");
        var gear = NewItem(Categories.ExpenseType, "تجهیزات");
        var hallA = NewItem(Categories.Hall, "سالن A");
        var hallB = NewItem(Categories.Hall, "سالن B");
        var location = NewItem(Categories.Location, "لوکیشن");
        var topic = NewItem(Categories.ProjectType, "موضوع");
        var studio = NewItem(Categories.Location, "لوکیشن دیگر");
        var crane = NewItem(Categories.ProjectMaterial, "کرین");
        var start = NewItem(Categories.DesignerSteps, "در حال طراحی");
        var end = NewItem(Categories.DesignerSteps, "تحویل طراحی");
        var filmEnd = NewItem(Categories.EditorSteps, "تحویل فیلم");
        end.Priority = filmEnd.Priority = 200;
        db.Set<Item>().AddRange(projectType, cash, card, rent, gear, hallA, hallB, location, topic, studio, crane, start, end, filmEnd);
        await db.SaveChangesAsync();

        var f1 = new Family { Title = "خانواده الف", Active = true, Address = "", CreatedById = adminId };
        var f2 = new Family { Title = "خانواده ب", Active = true, Address = "", CreatedById = adminId };
        db.Set<Family>().AddRange(f1, f2);
        await db.SaveChangesAsync();

        // ---- ledger: F1 is billed 1300 and paid 300 (owes 1000); F2 is billed 500 and paid 500 (settled)
        Invoice NewInvoice(Family f, int number, string date, decimal sum, decimal tax, decimal discount, Project? project = null, bool archived = false) => new()
        {
            FamilyId = f.Id,
            InvoiceNumber = number,
            Date = date,
            DateMiladi = G(date),
            SumPrice = sum,
            TaxPrice = tax,
            SumDiscount = discount,
            CreatedById = adminId,
            Guid = Guid.NewGuid(),
            Description = "",
            IsArchive = archived,
            ProjectId = project?.Id
        };
        Transaction NewTx(Family f, PayRegards regard, string date, decimal bed, decimal bes, Item? payType = null, Project? project = null) => new()
        {
            FamilyId = f.Id,
            PayRegard = regard,
            Date = date,
            MiladiDate = G(date),
            BedPrice = bed,
            BesPrice = bes,
            PayTypeId = payType?.Id,
            CreatedById = adminId,
            PriceUnit = "T",
            ProjectId = project?.Id,
            Description = ""
        };

        var statuses = await db.Set<ProjectStatus>().Where(x => x.TenantId == tenantId).ToListAsync();
        ProjectStatus Status(ProjectStatuses key) => statuses.FirstOrDefault(x => x.StepKey == key)
            ?? throw new InvalidOperationException("the new tenant has no project status " + key);

        Project NewProject(Family f, string code, ProjectStatus status, Item? step = null) => new()
        {
            Title = "پروژه " + code,
            Code = code,
            FamilyId = f.Id,
            StatusId = status.Id,
            CreatedById = adminId,
            CreationTime = G("1405/02/10"),
            DesignerStepId = step?.Id,
            LastStepChangeTime = G("1405/02/28"),
            Description = ""
        };
        var p1 = NewProject(f1, "9001", Status(ProjectStatuses.ReadyForWorking), start);
        var p2 = NewProject(f2, "9002", Status(ProjectStatuses.ReadyForWorking));
        p2.EditorStepId = filmEnd.Id;
        var p3 = NewProject(f1, "9003", Status(ProjectStatuses.SuccessFinished));
        var p4 = NewProject(f2, "9004", Status(ProjectStatuses.FailedFinished));
        p4.IsFailed = true;
        db.Set<Project>().AddRange(p1, p2, p3, p4);
        await db.SaveChangesAsync();
        db.Set<ProjectProjectType>().Add(new ProjectProjectType { ProjectId = p1.Id, ProjectTypeId = projectType.Id });

        db.Set<Invoice>().AddRange(
            NewInvoice(f1, 1001, "1405/02/10", 1000, 100, 100, p1),
            NewInvoice(f2, 1002, "1405/02/20", 500, 0, 0),
            NewInvoice(f1, 1003, "1405/05/05", 200, 0, 0),
            NewInvoice(f1, 1004, "1405/02/25", 400, 0, 0, p3),
            NewInvoice(f1, 1005, "1405/02/25", 7000, 0, 0, archived: true));
        db.Set<Transaction>().AddRange(
            NewTx(f1, PayRegards.InvoicePrice, "1405/02/10", 1300, 0),
            NewTx(f2, PayRegards.InvoicePrice, "1405/02/20", 500, 0),
            NewTx(f1, PayRegards.CustomerPay, "1405/02/12", 0, 300, cash, p1),
            NewTx(f1, PayRegards.CreditRefund, "1405/02/14", 40, 0),
            NewTx(f2, PayRegards.CustomerPay, "1405/03/01", 0, 500, card),
            NewTx(f2, PayRegards.ScheduleDeposit, "1405/04/01", 0, 100, cash));

        db.Set<Cost>().AddRange(
            new Cost { ExpenseTypeId = rent.Id, Price = 1000, Date = "1405/02/01", PayTypeId = cash.Id, PayFromId = adminId, CreatedById = adminId, Description = "" },
            new Cost { ExpenseTypeId = gear.Id, Price = 80, Date = "1405/02/20", PayTypeId = card.Id, PayFromId = adminId, CreatedById = adminId, Description = "", ProjectId = p1.Id },
            new Cost { ExpenseTypeId = gear.Id, Price = 300, Date = "1405/03/01", PayTypeId = card.Id, PayFromId = adminId, CreatedById = adminId, Description = "" });

        Schedule NewSchedule(Family f, string date, Item hall, int minutes, bool canceled) => new()
        {
            FamilyId = f.Id,
            Date = date,
            MiladiDate = G(date),
            HallId = hall.Id,
            Duration = minutes,
            Time = new TimeSpan(10, 30, 0),
            IsCanceled = canceled,
            PhotoTopicId = topic.Id,
            CreatedById = adminId,
            Description = ""
        };
        db.Set<Schedule>().AddRange(
            NewSchedule(f1, "1405/02/03", hallA, 60, false),
            NewSchedule(f2, "1405/02/04", hallA, 30, false),
            NewSchedule(f1, "1405/02/05", hallB, 45, true));

        Cheque NewCheque(Family f, string number, string bank, decimal amount, string due, ChequeStatuses status)
        {
            var c = new Cheque
            {
                FamilyId = f.Id,
                Amount = amount,
                CheckNumber = number,
                BankName = bank,
                OwnerName = "صاحب",
                DueDate = due,
                ReceivedDate = "1404/12/01",
                ReceivedTime = "10:00",
                BatchId = Guid.NewGuid(),
                IdempotencyKey = Guid.NewGuid().ToString("N"),
                CreatedById = adminId,
                Description = ""
            };
            db.Set<Cheque>().Add(c);
            db.Entry(c).Property(x => x.Status).CurrentValue = status; // private setter: seed states directly
            return c;
        }
        NewCheque(f1, "111", "ملت", 100, "1405/02/01", ChequeStatuses.Pending);   // pending + past due → overdue
        NewCheque(f1, "222", "ملی", 200, "1405/03/01", ChequeStatuses.Cleared);
        NewCheque(f2, "333", "ملت", 50, "1405/03/02", ChequeStatuses.Bounced);
        NewCheque(f2, "444", "ملی", 100, "1405/04/01", ChequeStatuses.Returned);  // 450 total in 1405
        NewCheque(f2, "555", "ملی", 70, "1499/01/01", ChequeStatuses.Pending);     // not yet due

        db.Set<StudioWorkDay>().AddRange(
            new StudioWorkDay
            {
                HallId = hallA.Id, Year = Year, Month = 2, Day = 3, MiladiDate = DateOnly.FromDateTime(G("1405/02/03")), CreatedById = adminId,
                Shifts = [new StudioWorkShift { TenantId = tenantId, ShiftNumber = 1, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(17), SlotDuration = 30 }]
            },
            new StudioWorkDay
            {
                HallId = hallA.Id, Year = Year, Month = 2, Day = 4, MiladiDate = DateOnly.FromDateTime(G("1405/02/04")), IsOff = true, CreatedById = adminId,
                Shifts = [new StudioWorkShift { TenantId = tenantId, ShiftNumber = 1, StartTime = TimeSpan.FromHours(9), EndTime = TimeSpan.FromHours(17), SlotDuration = 30 }]
            });
        await db.SaveChangesAsync();

        var sara = new User { FirstName = "سارا", LastName = "طراح", UserName = "sara", Password = "x", Mobile = "09120000009", Active = true, CreatedById = adminId };
        db.Set<User>().Add(sara);
        await db.SaveChangesAsync();
        var saraRole = new UserRole { UserId = sara.Id, RoleId = (byte)Roles.Photographer, Active = true };
        db.Set<UserRole>().Add(saraRole);
        await db.SaveChangesAsync();

        // ---- production: one project time per project, with the active photo / video / album part
        ProjectTime NewTime(Project p, Item at, bool photos = false, bool videos = false, bool albums = false) => new()
        {
            ProjectId = p.Id,
            Date = "1405/02/10",
            LocationId = at.Id,
            HallId = hallA.Id,
            CreatedById = adminId,
            PhotosActive = photos,
            VideosActive = videos,
            AlbumActive = albums
        };
        var time1 = NewTime(p1, studio, photos: true);
        var time2 = NewTime(p2, location, videos: true);
        var time3 = NewTime(p3, location, albums: true);
        time1.StaffsActive = time1.EquipmentsActive = true;
        db.Set<ProjectTime>().AddRange(time1, time2, time3);
        await db.SaveChangesAsync();
        db.Set<ProjectPhoto>().Add(new ProjectPhoto { ProjectTimeId = time1.Id, DesignerId = sara.Id, DeliveryDate = "1405/03/15", CreatedById = adminId });
        db.Set<ProjectVideo>().Add(new ProjectVideo { ProjectTimeId = time2.Id, EditorId = sara.Id, DeliveryDate = "1405/04/01", Title = "ویدیو", CreatedById = adminId });
        db.Set<ProjectAlbum>().Add(new ProjectAlbum { ProjectTimeId = time3.Id, DesignerId = sara.Id, DeliveryDate = "1405/03/20", CreatedById = adminId });
        var isToman = await CustomerBalanceReader.IsTomanAsync(new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance), tenantId, default);
        db.Set<ProjectStaff>().Add(new ProjectStaff { ProjectTimeId = time1.Id, StaffUserRoleId = saraRole.Id, Fee = new IranianMoney(200, isToman), CreatedById = adminId });
        db.Set<ProjectEquipment>().Add(new ProjectEquipment { ProjectTimeId = time1.Id, EquipmentId = crane.Id, Cost = new IranianMoney(50, isToman), Description = "", CreatedById = adminId });
        // The context records today's day by itself; the test needs its own days, and p4 is an old project without a recorded move.
        await db.Set<ProductionTransition>().Where(x => x.TenantId == tenantId).ExecuteDeleteAsync();
        db.Set<ProductionTransition>().AddRange(
            new ProductionTransition { TenantId = tenantId, ProjectId = p2.Id, Kind = ProductionTransitionKind.VideoStage, ToId = filmEnd.Id, EnteredAtUtc = G("1405/02/20") },
            new ProductionTransition { TenantId = tenantId, ProjectId = p3.Id, Kind = ProductionTransitionKind.ProjectStatus, ToId = p3.StatusId, EnteredAtUtc = G("1405/02/21") });
        ProjectReturn NewReturn(string day, bool correction) => new()
        {
            ProjectId = p1.Id, Kind = ProductionTransitionKind.PhotoStage, FromId = end.Id, ToId = start.Id, FromTitle = end.Title, ToTitle = start.Title, Reason = "رنگ‌ها",
            IsCorrection = correction, AtUtc = G(day), CreatedById = adminId
        };
        db.Set<ProjectReturn>().AddRange(NewReturn("1405/02/22", true), NewReturn("1405/02/23", false), NewReturn("1405/03/01", true));
        await db.SaveChangesAsync();

        return new Seeded(rent.Id, studio.Id);
    }
}
