using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Models.Payments;
using Studio.Application.Features.CustomerPanel;
using Studio.Application.Features.ShortUrl.Commands;
using Studio.Application.Features.Transactions.Commands.CustomerCreateOnlinePayment;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.PG;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.CustomerPanel;

using ProjectStatus = Studio.Domain.Entities.Projects.ProjectStatus;

/// <summary>What the customer sees and what the pay button charges.</summary>
public class CustomerPanelTests
{
    private readonly ProjectPhotos.InMemoryPhotoStore Photos = new();
    private const long Father = 51, Mother = 52, Stranger = 99;

    private sealed class Customer(long personId) : ICurrentUserService
    {
        public long UserId => personId;
        public long UserRoleId => 0;
        public Roles Role => default;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("");
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = 1, Domain = "https://studio.test" };
    }

    /// <summary>1450/01/15 12:00 in Tehran.</summary>
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(new System.Globalization.PersianCalendar()
            .ToDateTime(1450, 1, 15, 12, 0, 0, 0), TimeSpan.FromHours(3.5));
    }

    private static Family AddFamily(IStudioUnitOfWork uow, long id, long father, long mother)
    {
        var family = new Family
        {
            Id = id, TenantId = 1, Title = $"خانواده {id}", FatherId = father, MotherId = mother, Transactions = [],
            Father = new Person { Id = father, FirstName = "علی", LastName = "احمدی", Mobile = "09121234567" },
            Mother = new Person { Id = mother, FirstName = "نگار", LastName = "رضایی", Mobile = "09121234568" }
        };
        uow.Families.Add(family);
        return family;
    }

    private static Transaction Pay(IStudioUnitOfWork uow, Family family, long id, PayRegards regard, decimal bed, decimal bes,
        long? invoiceId = null, long? scheduleId = null)
    {
        var row = new Transaction
        {
            Id = id, TenantId = 1, FamilyId = family.Id, PayRegard = regard, BedPrice = bed, BesPrice = bes, InvoiceId = invoiceId,
            ScheduleId = scheduleId, Date = "1450/01/10", MiladiDate = new DateTime(2071, 3, 30), Description = "یادداشت داخلی"
        };
        family.Transactions.Add(row);
        uow.Transactions.Add(row);
        return row;
    }

    private async Task<CustomerPanelDto> PanelAsync(IStudioUnitOfWork uow, long personId = Father)
    {
        var result = await new GetCustomerPanelQueryHandler(uow, new Customer(personId), new Tenant(), new Clock(), Photos)
            .Handle(new GetCustomerPanelQuery(), default);
        Assert.True(result.Success, result.Message);
        return result.Data;
    }

    private static void AddSchedule(IStudioUnitOfWork uow, long id, long familyId, string date, int hour, bool canceled = false, bool deposit = false)
        => uow.Schedules.Add(new Schedule
        {
            Id = id, FamilyId = familyId, Date = date, Time = TimeSpan.FromHours(hour), EndTime = TimeSpan.FromHours(hour + 1),
            PhotoTopic = new Item { Title = "نوزاد" }, LocationId = 7, Location = new Item { Id = 7, Title = "شعبه یک" }, Hall = new Item { Title = "سالن آبی" },
            IsCanceled = canceled, CancelDesc = "یادداشت داخلی", Description = "یادداشت داخلی", RequiredGetDeposit = deposit
        });

    [Fact]
    public async Task Appointments_are_sorted_upcoming_first_and_have_the_right_state()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var family = AddFamily(uow, 50, Father, Mother);
        AddSchedule(uow, 1, 50, "1450/01/10", 9);
        AddSchedule(uow, 2, 50, "1450/01/15", 10);                    // earlier today: over at 11
        AddSchedule(uow, 3, 50, "1450/01/15", 18);                    // later today
        AddSchedule(uow, 4, 50, "1450/02/01", 9, deposit: true);      // not paid
        AddSchedule(uow, 5, 50, "1450/02/02", 9, deposit: true);      // paid
        AddSchedule(uow, 6, 50, "1450/02/03", 9, canceled: true);
        AddSchedule(uow, 7, 50, "1450/02/04", 9, deposit: true);      // website receipt not checked yet
        AddSchedule(uow, 8, 50, "1450/02/05", 9, deposit: true);      // its payment was voided
        AddSchedule(uow, 9, 60, "1450/02/06", 9);                     // another family
        Pay(uow, family, 1, PayRegards.ScheduleDeposit, 0, 100, scheduleId: 5);
        Pay(uow, family, 2, PayRegards.ScheduleDeposit, 0, 100, scheduleId: 8).IsVoided = true;
        uow.BookingRequests.Add(new BookingRequest { ScheduleId = 7, Status = BookingRequestStatus.PendingReview });
        uow.LocationProfiles.Add(new LocationProfile { ItemId = 7, City = "تهران", Address = "خیابان یک" });

        var rows = (await PanelAsync(uow)).Appointments;

        Assert.Equal([3L, 4, 5, 7, 8, 6, 2, 1], rows.Select(x => x.Id));
        Assert.Equal(["confirmed", "awaitingDeposit", "confirmed", "awaitingReview", "awaitingDeposit", "canceled", "past", "past"],
            rows.Select(x => x.State));
        Assert.Equal(("18:00", "19:00", "شعبه یک", "سالن آبی", "تهران", "خیابان یک"),
            (rows[0].Time, rows[0].EndTime, rows[0].Branch, rows[0].Hall, rows[0].City, rows[0].Address));
    }

    [Fact]
    public async Task Projects_always_show_their_delivery_open_work_first()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        AddFamily(uow, 50, Father, Mother);
        ProjectTime Time(long id, ProjectStatuses step, bool failed = false, long familyId = 50)
        {
            var project = new Project { Id = id, FamilyId = familyId, Code = $"P{id}", Title = $"پروژه {id}", IsFailed = failed,
                Status = new ProjectStatus { Title = "وضعیت آتلیه", StepKey = step }, CreationTime = new DateTime(2071, 1, (int)id) };
            uow.Projects.Add(project);
            var time = new ProjectTime { Id = id, ProjectId = id, Project = project, Date = "1450/01/05", Time = TimeSpan.FromHours(10),
                Location = new Item { Title = "شعبه یک" }, Hall = new Item { Title = "سالن آبی" }, PhotosActive = true, VideosActive = true };
            uow.ProjectTimes.Add(time);
            return time;
        }
        void Photo(ProjectTime time, string due, DateTime? done = null)
            => uow.ProjectPhotos.Add(new ProjectPhoto { ProjectTime = time, DeliveryDate = due, DoneAtUtc = done });

        var active = Time(1, ProjectStatuses.ReadyForWorking);
        Photo(active, "1450/03/01");
        Photos.Photos.Add(new ProjectPhotoFile { ProjectId = 1, Project = active.Project, Ready = true });
        Photo(active, "1450/05/01", done: DateTime.UtcNow);                                                     // finished
        uow.ProjectVideos.Add(new ProjectVideo { ProjectTime = active, DeliveryDate = "1450/04/01" });
        uow.ProjectAlbums.Add(new ProjectAlbum { ProjectTime = active, DeliveryDate = "1450/06/01" });          // section off
        Photo(Time(2, ProjectStatuses.ReadyForWorking), "1450/01/14");                                          // passed
        Photo(Time(3, ProjectStatuses.SuccessFinished), "1449/12/01", done: DateTime.UtcNow);
        Photo(Time(4, ProjectStatuses.ReadyForWorking, failed: true), "1450/03/01");
        Time(5, ProjectStatuses.ReadyForWorking, familyId: 60);

        var rows = (await PanelAsync(uow)).Projects;

        Assert.Equal(["P4", "P3", "P2", "P1"], rows.Select(x => x.Code));
        Assert.Equal(["stopped", "done", "active", "active"], rows.Select(x => x.State));
        Assert.Equal([GetCustomerPanelQueryHandler.StoppedTitle, "وضعیت آتلیه", "وضعیت آتلیه", "وضعیت آتلیه"], rows.Select(x => x.Status));
        Assert.Equal(["1450/03/01", "1449/12/01", "1450/01/14", "1450/04/01"], rows.Select(x => x.DeliveryDate));
        Assert.Equal([0, 0, 0, 1], rows.Select(x => x.PhotoCount));
        Assert.Equal(("1450/01/05", "10:00", "شعبه یک"), (rows[3].Times[0].Date, rows[3].Times[0].Time, rows[3].Times[0].Branch));
    }

    private static Family Indebted(IStudioUnitOfWork uow)
    {
        var family = AddFamily(uow, 50, Father, Mother);
        uow.Invoices.Add(new Invoice { Id = 5, FamilyId = 50, InvoiceNumber = 1001, Date = "1450/01/02", Guid = Guid.NewGuid(), Description = "یادداشت داخلی" });
        Pay(uow, family, 1, PayRegards.InvoicePrice, 1000, 0, 5);
        Pay(uow, family, 2, PayRegards.InvoiceDiscount, 0, 100, 5);
        Pay(uow, family, 3, PayRegards.CustomerPay, 0, 300);
        uow.PaymentAllocations.Add(new PaymentAllocation { Id = 1, PaymentId = 3, InvoiceId = 5, Amount = 300, Payment = family.Transactions.Last() });
        // A voided payment and the row that cancels it.
        Pay(uow, family, 4, PayRegards.CustomerPay, 0, 700).IsVoided = true;
        Pay(uow, family, 5, PayRegards.CustomerPay, 700, 0).VoidOfTransactionId = 4;
        return family;
    }

    [Fact]
    public async Task Finance_shows_the_ledger_without_voided_rows_or_staff_notes()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        Indebted(uow);

        var panel = await PanelAsync(uow);

        Assert.Equal((600L, 0L), (panel.Debt, panel.Credit));
        Assert.False(panel.CanPayOnline); // no gateway
        var invoice = Assert.Single(panel.Invoices);
        Assert.Equal(("1001", 900L, 300L, 600L), (invoice.Number, invoice.Payable, invoice.Paid, invoice.Balance));
        Assert.Equal(300, Assert.Single(panel.Payments).Amount);
        Assert.DoesNotContain("یادداشت داخلی", System.Text.Json.JsonSerializer.Serialize(panel,
            new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));

        uow.Settings.Add(new Setting { TenantId = 1, Key = SettingKeys.PaymentGatewayName, Value = "zarinpal" });
        Assert.True((await PanelAsync(uow)).CanPayOnline);
        Assert.Equal("نگار رضایی", (await PanelAsync(uow, Mother)).CustomerName);
    }

    [Fact]
    public async Task A_person_without_a_family_sees_nothing()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        Indebted(uow);
        var result = await new GetCustomerPanelQueryHandler(uow, new Customer(Stranger), new Tenant(), new Clock(), Photos)
            .Handle(new GetCustomerPanelQuery(), default);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
    }

    private sealed class Gateway : IPaymentGateway, IPaymentGatewaySelector
    {
        public PGBeginRequest? Asked { get; private set; }
        public IPaymentGateway GetGateway(string name) => this;
        public Task<Result<PGResponseData>> BeginAsync(PGBeginRequest p, CancellationToken ct)
        {
            Asked = p;
            return Task.FromResult(Result<PGResponseData>.Ok(new PGResponseData { Url = "https://gateway.test/1", Authority = "A" }));
        }
        public Task<Result<PGVerifyResponseData>> VerifyAsync(PGVerifyRequest p, CancellationToken ct) => throw new NotSupportedException();
    }

    [Fact]
    public async Task The_pay_button_charges_the_debt_of_the_family_on_the_page_even_with_a_second_family()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        Pay(uow, AddFamily(uow, 60, Father, 61), 90, PayRegards.InvoicePrice, 5000, 0); // younger family of the same father
        Indebted(uow);
        uow.Persons.Add(new Person { Id = Father, Mobile = "09121234567" });
        uow.Settings.Add(new Setting { TenantId = 1, Key = SettingKeys.PaymentGatewayName, Value = "zarinpal" });
        uow.Settings.Add(new Setting { TenantId = 1, Key = SettingKeys.IsToman, Value = "1" });
        var gateway = new Gateway();

        var panel = await PanelAsync(uow);
        var result = await new CustomerCreateOnlinePaymentCommandHandler(new Tenant(), gateway, uow, new Customer(Father))
            .Handle(new CustomerCreateOnlinePaymentCommand { ClickInfo = new ClickInfoDto() }, default);

        Assert.True(result.Success, result.Message);
        var payment = Assert.Single(uow.OnlinePayments);
        Assert.Equal((50L, 600m), (payment.FamilyId, payment.Price));
        Assert.Equal(panel.Debt, (long)payment.Price);
        Assert.Equal(6000, gateway.Asked!.Amount); // rial
        Assert.StartsWith("https://studio.test/PayResult?t=", gateway.Asked.CallbackUrl);
    }
}
