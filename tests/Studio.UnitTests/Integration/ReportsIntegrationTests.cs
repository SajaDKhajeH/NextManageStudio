using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Reports;
using Studio.Application.Features.Reports.Queries.GetAppointmentsReport;
using Studio.Application.Features.Reports.Queries.GetChequesReport;
using Studio.Application.Features.Reports.Queries.GetExpensesReport;
using Studio.Application.Features.Reports.Queries.GetInvoicesReport;
using Studio.Application.Features.Reports.Queries.GetPaymentsReport;
using Studio.Application.Features.Reports.Queries.GetProductionReport;
using Studio.Application.Features.Reports.Queries.GetReportLookups;
using Studio.Application.Features.Reports.Queries.GetTrackingReport;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Extentions;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Management reports against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Creates a
/// throw-away tenant, seeds a small hand-computable data set inside the test's own transaction and rolls it back —
/// nothing is left behind. Proves every report's SQL translates and that KPIs / trend / breakdown / rows / paging /
/// filters / tenant isolation are right.
/// </summary>
public class ReportsIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Year = 1405;

    private sealed class AdminUser : ICurrentUserService
    {
        public long UserId => 0;
        public long UserRoleId => 0;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("admin");
    }

    private static async Task<T> Value<T>(Task<Result<T>> call)
    {
        var result = await call;
        Assert.True(result.Success, result.Message);
        return result.Data;
    }

    private static decimal Kpi(ReportPayloadDto p, string key) => p.Kpis.Single(k => k.Key == key).Value;

    private static IEnumerable<T> Rows<T>(ReportPayloadDto p) => p.Rows.Cast<T>();

    [Fact]
    public async Task Every_report_translates_to_sql_and_returns_correct_figures()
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

            // ---------------------------------------------------------------- invoices
            var inv = new GetInvoicesReportQueryHandler(uow);
            var invoices = await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, PageSize = 50 }, default));
            Assert.Equal(3, invoices.Total);
            Assert.Equal(1700, Kpi(invoices, "invoiceValue"));
            Assert.Equal(100, Kpi(invoices, "discount"));
            Assert.Equal(1000, Kpi(invoices, "balance")); // F1 owes 1000 — counted once although F1 has two invoices
            Assert.Equal(3, Kpi(invoices, "invoiceCount"));
            Assert.Equal(12, invoices.Trend.Labels.Count);
            Assert.Equal(1500, invoices.Trend.Values[1]);  // ordibehesht: 1000 + 500
            Assert.Equal(200, invoices.Trend.Values[4]);   // mordad
            Assert.Equal(["بدهکار", "تسویه"], invoices.Breakdown.Select(b => b.Label));
            var invRows = Rows<InvoiceReportRowDto>(invoices).ToList();
            Assert.Equal("1405/05/05", invRows[0].Date);   // newest first
            Assert.Equal(1000, invRows.Single(r => r.Code == "1001").InvoiceValue);
            Assert.Equal(1000, invRows.Single(r => r.Code == "1001").Balance);
            Assert.Equal(0, invRows.Single(r => r.Code == "1002").Balance);
            Assert.Equal(2, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, PaymentStatus = ReportRules.Debtor }, default))).Total);
            Assert.Equal(1, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, PaymentStatus = ReportRules.PaidOff }, default))).Total);
            Assert.Equal(1, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, ProjectTypeId = seeded.ProjectTypeId }, default))).Total);
            Assert.Equal(2, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, SearchText = "الف" }, default))).Total);
            Assert.Equal(1, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, SearchText = "1002" }, default))).Total);
            var month2 = await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, Month = 2 }, default));
            Assert.Equal(2, month2.Total);
            Assert.Equal(31, month2.Trend.Labels.Count);   // single month → daily series (Ordibehesht has 31 days)
            Assert.Equal(1000, month2.Trend.Values[9]);    // day 10
            Assert.Equal(0, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = 1406 }, default))).Total);
            var paged = await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year, PageIndex = 1, PageSize = 2 }, default));
            Assert.Equal((3, 1), (paged.Total, paged.Rows.Count)); // total is the filtered count, rows only the page

            // ---------------------------------------------------------------- payments
            var pay = new GetPaymentsReportQueryHandler(uow);
            var payments = await Value(pay.Handle(new GetPaymentsReportQuery { Year = Year }, default));
            Assert.Equal(3, payments.Total);               // invoice-price ledger rows are not receipts
            Assert.Equal(900, Kpi(payments, "amount"));
            Assert.Equal(3, Kpi(payments, "paymentCount"));
            Assert.Equal(900, Kpi(payments, "inPerson"));
            Assert.Equal(0, Kpi(payments, "online"));
            Assert.Equal(300, payments.Trend.Values[1]);
            Assert.Equal(500, payments.Trend.Values[2]);
            Assert.Equal("کارت", payments.Breakdown[0].Label);
            Assert.Equal(500, payments.Breakdown[0].Value);
            Assert.Equal("1405/04/01", Rows<PaymentReportRowDto>(payments).First().Date);
            Assert.Equal(1, (await Value(pay.Handle(new GetPaymentsReportQuery { Year = Year, PayTypeId = seeded.CardPayTypeId }, default))).Total);
            Assert.Equal(3, (await Value(pay.Handle(new GetPaymentsReportQuery { Year = Year, RegistrarId = admin.Id }, default))).Total);
            Assert.Equal(0, (await Value(pay.Handle(new GetPaymentsReportQuery { Year = Year, RegistrarId = admin.Id + 999 }, default))).Total);

            // ---------------------------------------------------------------- expenses
            var exp = new GetExpensesReportQueryHandler(uow);
            var expenses = await Value(exp.Handle(new GetExpensesReportQuery { Year = Year }, default));
            Assert.Equal(2, expenses.Total);
            Assert.Equal((1300, 2, 650, 1000), (Kpi(expenses, "amount"), Kpi(expenses, "costCount"), Kpi(expenses, "avgCost"), Kpi(expenses, "maxCost")));
            Assert.Equal("اجاره", expenses.Breakdown[0].Label);
            Assert.Equal(1000, expenses.Trend.Values[1]);
            Assert.Equal(1, (await Value(exp.Handle(new GetExpensesReportQuery { Year = Year, ExpenseTypeId = seeded.RentTypeId }, default))).Total);
            Assert.Equal(2, (await Value(exp.Handle(new GetExpensesReportQuery { Year = Year, PayerId = admin.Id }, default))).Total);
            var emptyExp = await Value(exp.Handle(new GetExpensesReportQuery { Year = 1406 }, default));
            Assert.Equal((0, 0), (Kpi(emptyExp, "avgCost"), Kpi(emptyExp, "maxCost"))); // no divide-by-zero / empty max

            // ---------------------------------------------------------------- appointments
            var app = new GetAppointmentsReportQueryHandler(uow);
            var appointments = await Value(app.Handle(new GetAppointmentsReportQuery { Year = Year }, default));
            Assert.Equal(3, appointments.Total);           // the table lists cancelled ones too
            Assert.Equal((2, 90, 1.5m, 1), (Kpi(appointments, "bookings"), Kpi(appointments, "minutes"), Kpi(appointments, "hours"), Kpi(appointments, "uniqueHall")));
            Assert.Equal("سالن A", appointments.Breakdown.Single().Label);
            Assert.Equal(2, appointments.Trend.Values[1]);
            Assert.Contains(Rows<AppointmentReportRowDto>(appointments), r => r.AppointmentStatus == ReportRules.Canceled);
            var canceled = await Value(app.Handle(new GetAppointmentsReportQuery { Year = Year, Status = ReportRules.Canceled }, default));
            Assert.Equal((1, 1, 45), (canceled.Total, (int)Kpi(canceled, "bookings"), (int)Kpi(canceled, "minutes")));
            Assert.Equal(2, (await Value(app.Handle(new GetAppointmentsReportQuery { Year = Year, Status = ReportRules.Registered }, default))).Total);
            Assert.Equal(1, (await Value(app.Handle(new GetAppointmentsReportQuery { Year = Year, HallId = seeded.HallBId }, default))).Total);

            // ---------------------------------------------------------------- cheques
            var chq = new GetChequesReportQueryHandler(uow);
            var cheques = await Value(chq.Handle(new GetChequesReportQuery { Year = Year }, default));
            Assert.Equal(4, cheques.Total);
            Assert.Equal((450, 0, 100, 200), (Kpi(cheques, "amount"), Kpi(cheques, "pendingAmount"), Kpi(cheques, "overdueAmount"), Kpi(cheques, "clearedAmount")));
            Assert.Contains(cheques.Breakdown, b => b.Label == ReportRules.ChequeOverdue && b.Value == 100);
            Assert.Equal(ReportRules.ChequeOverdue, Rows<ChequeReportRowDto>(cheques).First().ChequeStatus); // oldest due date first
            Assert.Equal(1, (await Value(chq.Handle(new GetChequesReportQuery { Year = Year, Status = ReportRules.ChequeOverdue }, default))).Total);
            Assert.Equal(1, (await Value(chq.Handle(new GetChequesReportQuery { Year = Year, Status = ReportRules.ChequeCleared }, default))).Total);
            Assert.Equal(2, (await Value(chq.Handle(new GetChequesReportQuery { Year = Year, Bank = "ملت" }, default))).Total);
            var future = await Value(chq.Handle(new GetChequesReportQuery { Year = 1499 }, default));
            Assert.Equal((70, 0), (Kpi(future, "pendingAmount"), Kpi(future, "overdueAmount"))); // not yet due → pending, not overdue
            Assert.Equal(ReportRules.ChequePending, Rows<ChequeReportRowDto>(future).Single().ChequeStatus);

            // ---------------------------------------------------------------- tracking
            var trk = new GetTrackingReportQueryHandler(uow);
            var tracking = await Value(trk.Handle(new GetTrackingReportQuery { Year = Year }, default));
            Assert.Equal(3, tracking.Total);
            Assert.Equal((3, 1, 2, 1), (Kpi(tracking, "followups"), Kpi(tracking, "openCount"), Kpi(tracking, "closedCount"), Kpi(tracking, "successCount")));
            Assert.Equal(3, tracking.Trend.Values[1]);     // all three opened in ordibehesht
            Assert.Equal(2, tracking.Breakdown.Single(b => b.Label == ReportRules.TrackClosed).Value);
            var open = Rows<TrackingReportRowDto>(tracking).Single(r => r.TrackingStatus == ReportRules.TrackOpen);
            Assert.Equal(("1405/02/12", (string?)null), (open.LastDate, open.Result));
            Assert.False(string.IsNullOrWhiteSpace(open.Assignee)); // who logged the latest entry
            Assert.Equal(2, (await Value(trk.Handle(new GetTrackingReportQuery { Year = Year, Status = ReportRules.TrackClosed }, default))).Total);
            Assert.Equal(1, (await Value(trk.Handle(new GetTrackingReportQuery { Year = Year, Result = ReportRules.TrackSuccess }, default))).Total);
            Assert.Equal(1, (await Value(trk.Handle(new GetTrackingReportQuery { Year = Year, Result = ReportRules.TrackFailed }, default))).Total);
            Assert.Equal(2, (await Value(trk.Handle(new GetTrackingReportQuery { Year = Year, TypeId = seeded.CallTrackTypeId }, default))).Total);

            // ---------------------------------------------------------------- production
            var prod = new GetProductionReportQueryHandler(uow);
            var production = await Value(prod.Handle(new GetProductionReportQuery { Year = Year }, default));
            Assert.Equal(3, production.Total);             // photo + video + album pipelines, one row each
            Assert.Equal((3, 1, 2, 0), (Kpi(production, "projects"), Kpi(production, "readyCount"), Kpi(production, "overdueCount"), Kpi(production, "ongoingCount")));
            var prodRows = Rows<ProductionReportRowDto>(production).ToList();
            Assert.Equal(ReportRules.StageReady, prodRows.Single(r => r.ProductionType == ReportRules.TypePhoto).ProductionStage);
            Assert.Equal(ReportRules.StageWaiting, prodRows.Single(r => r.ProductionType == ReportRules.TypeVideo).ProductionStage);
            Assert.Equal(ReportRules.StageDelivered, prodRows.Single(r => r.ProductionType == ReportRules.TypeAlbum).ProductionStage);
            Assert.Equal("بله", prodRows.Single(r => r.ProductionType == ReportRules.TypePhoto).IsOverdue);
            Assert.Equal("خیر", prodRows.Single(r => r.ProductionType == ReportRules.TypeAlbum).IsOverdue); // delivered is never overdue
            Assert.Equal("1405/03/15", prodRows.Single(r => r.ProductionType == ReportRules.TypePhoto).DueDate);
            Assert.Equal(3, production.Breakdown.Count);
            Assert.Equal(1, (await Value(prod.Handle(new GetProductionReportQuery { Year = Year, Type = ReportRules.TypePhoto }, default))).Total);
            Assert.Equal(1, (await Value(prod.Handle(new GetProductionReportQuery { Year = Year, Stage = ReportRules.StageDelivered }, default))).Total);
            Assert.Equal(0, (await Value(prod.Handle(new GetProductionReportQuery { Year = Year, Type = ReportRules.TypeAlbum, Stage = ReportRules.StageWaiting }, default))).Total);

            // ---------------------------------------------------------------- lookups
            var lookups = new GetReportLookupsQueryHandler(uow, new AdminUser());
            var payLookups = await Value(lookups.Handle(new GetReportLookupsQuery("payments"), default));
            Assert.Contains(payLookups["method"], x => x.Label == "کارت" && x.Value == seeded.CardPayTypeId.ToString());
            Assert.Contains(payLookups["registrar"], x => x.Value == admin.Id.ToString());
            Assert.Contains((await Value(lookups.Handle(new GetReportLookupsQuery("cheques"), default)))["bank"], x => x.Value == "ملت");
            Assert.False((await lookups.Handle(new GetReportLookupsQuery("nope"), default)).Success);
            var secretary = new GetReportLookupsQueryHandler(uow, new SecretaryUser());
            Assert.Equal(ErrorType.Forbidden, (await secretary.Handle(new GetReportLookupsQuery("expenses"), default)).ErrorType);
            Assert.True((await secretary.Handle(new GetReportLookupsQuery("invoices"), default)).Success);

            // ---------------------------------------------------------------- tenant isolation
            var other = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("other", "09120000001", $"oth-{Guid.NewGuid():N}"[..20] + ".test", "other", ""), default);
            Assert.True(other.Success, other.Message);
            uow.UseTenant(other.Data.TenantId);
            Assert.Equal(0, (await Value(inv.Handle(new GetInvoicesReportQuery { Year = Year }, default))).Total);
            Assert.Equal(0, (await Value(chq.Handle(new GetChequesReportQuery { Year = Year }, default))).Total);
            Assert.Equal(0, (await Value(prod.Handle(new GetProductionReportQuery { Year = Year }, default))).Total);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }

    private sealed class SecretaryUser : ICurrentUserService
    {
        public long UserId => 0;
        public long UserRoleId => 0;
        public Roles Role => Roles.Secretary;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("m");
    }

    private sealed record Seeded(long ProjectTypeId, long CardPayTypeId, long RentTypeId, long HallBId, long CallTrackTypeId);

    private static DateTime G(string jalali) => jalali.ToMiladi().AddHours(10);

    private static async Task<Seeded> Seed(StudioDbContext db, int tenantId, User admin)
    {
        long adminId = admin.Id;
        Item NewItem(Categories category, string title, bool agreement = false) => new()
        {
            CategoryId = (short)category,
            Title = title,
            Active = true,
            CustomerAgreement = agreement,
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
        var call = NewItem(Categories.TrackType, "تماس");
        var contract = NewItem(Categories.TrackType, "قرارداد");
        var designerStep = NewItem(Categories.DesignerSteps, "نمایش به مشتری", agreement: true);
        db.Set<Item>().AddRange(projectType, cash, card, rent, gear, hallA, hallB, location, topic, call, contract, designerStep);
        await db.SaveChangesAsync();

        var f1 = new Family { Title = "خانواده الف", Active = true, Address = "", CreatedById = adminId };
        var f2 = new Family { Title = "خانواده ب", Active = true, Address = "", CreatedById = adminId };
        db.Set<Family>().AddRange(f1, f2);
        await db.SaveChangesAsync();

        // ---- ledger: F1 is billed 1300 and paid 300 (owes 1000); F2 is billed 500 and paid 500 (settled)
        Invoice NewInvoice(Family f, int number, string date, decimal sum, decimal tax, decimal discount, Project? project = null) => new()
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
            ProjectId = project?.Id
        };
        Transaction NewTx(Family f, PayRegards regard, string date, decimal bed, decimal bes, Item? payType = null) => new()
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
            Description = ""
        };
        var p1 = NewProject(f1, "9001", Status(ProjectStatuses.ReadyForWorking), designerStep);
        var p2 = NewProject(f2, "9002", Status(ProjectStatuses.ReadyForWorking));
        var p3 = NewProject(f1, "9003", Status(ProjectStatuses.SuccessFinished));
        db.Set<Project>().AddRange(p1, p2, p3);
        await db.SaveChangesAsync();
        db.Set<ProjectProjectType>().Add(new ProjectProjectType { ProjectId = p1.Id, ProjectTypeId = projectType.Id });

        db.Set<Invoice>().AddRange(
            NewInvoice(f1, 1001, "1405/02/10", 1000, 100, 100, p1),
            NewInvoice(f2, 1002, "1405/02/20", 500, 0, 0),
            NewInvoice(f1, 1003, "1405/05/05", 200, 0, 0));
        db.Set<Transaction>().AddRange(
            NewTx(f1, PayRegards.InvoicePrice, "1405/02/10", 1300, 0),
            NewTx(f2, PayRegards.InvoicePrice, "1405/02/20", 500, 0),
            NewTx(f1, PayRegards.CustomerPay, "1405/02/12", 0, 300, cash),
            NewTx(f2, PayRegards.CustomerPay, "1405/03/01", 0, 500, card),
            NewTx(f2, PayRegards.ScheduleDeposit, "1405/04/01", 0, 100, cash));

        db.Set<Cost>().AddRange(
            new Cost { ExpenseTypeId = rent.Id, Price = 1000, Date = "1405/02/01", PayTypeId = cash.Id, PayFromId = adminId, CreatedById = adminId, Description = "" },
            new Cost { ExpenseTypeId = gear.Id, Price = 300, Date = "1405/03/01", PayTypeId = card.Id, PayFromId = adminId, CreatedById = adminId, Description = "" });

        Schedule NewSchedule(Family f, string date, Item hall, int minutes, bool canceled) => new()
        {
            FamilyId = f.Id,
            Date = date,
            MiladiDate = G(date),
            HallId = hall.Id,
            Duration = minutes,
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

        var t1 = new Track { FamilyId = f1.Id, TypeId = call.Id, IsCaseClosed = false, CreatedById = adminId, CreationTime = G("1405/02/10") };
        var t2 = new Track { FamilyId = f2.Id, TypeId = contract.Id, IsCaseClosed = true, CloseSuccess = true, ClosedById = adminId, ClosedTime = G("1405/02/15"), CreatedById = adminId, CreationTime = G("1405/02/11") };
        var t3 = new Track { FamilyId = f1.Id, TypeId = call.Id, IsCaseClosed = true, CloseSuccess = false, ClosedById = adminId, ClosedTime = G("1405/02/16"), CreatedById = adminId, CreationTime = G("1405/02/12") };
        db.Set<Track>().AddRange(t1, t2, t3);
        await db.SaveChangesAsync();
        db.Set<TrackDetail>().Add(new TrackDetail { TrackId = t1.Id, Date = "1405/02/12", MiladiDate = G("1405/02/12"), Time = "10:00", Desc = "تماس", CreatedById = adminId });

        // ---- production: one project time per project, with the active photo / video / album part
        ProjectTime NewTime(Project p, bool photos = false, bool videos = false, bool albums = false) => new()
        {
            ProjectId = p.Id,
            Date = "1405/02/10",
            LocationId = location.Id,
            HallId = hallA.Id,
            CreatedById = adminId,
            PhotosActive = photos,
            VideosActive = videos,
            AlbumActive = albums
        };
        var time1 = NewTime(p1, photos: true);
        var time2 = NewTime(p2, videos: true);
        var time3 = NewTime(p3, albums: true);
        db.Set<ProjectTime>().AddRange(time1, time2, time3);
        await db.SaveChangesAsync();
        db.Set<ProjectPhoto>().Add(new ProjectPhoto { ProjectTimeId = time1.Id, DesignerId = adminId, DeliveryDate = "1405/03/15", CreatedById = adminId });
        db.Set<ProjectVideo>().Add(new ProjectVideo { ProjectTimeId = time2.Id, EditorId = adminId, DeliveryDate = "1405/04/01", Title = "ویدیو", CreatedById = adminId });
        db.Set<ProjectAlbum>().Add(new ProjectAlbum { ProjectTimeId = time3.Id, DesignerId = adminId, DeliveryDate = "1405/03/20", CreatedById = adminId });
        await db.SaveChangesAsync();

        return new Seeded(projectType.Id, card.Id, rent.Id, hallB.Id, call.Id);
    }
}
