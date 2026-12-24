using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerProfile;
using Studio.Application.Features.Site.Leads;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;
using Studio.Application.Features.Tracks.Queries.GetTrackGrid;
using Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Constants;
using Studio.UnitTests.Tenancy;
using static Studio.UnitTests.Integration.SiteHoldIntegrationTests;
using Tenant = Studio.UnitTests.Integration.SiteHoldIntegrationTests.Tenant;

namespace Studio.UnitTests.Integration;

/// <summary>
/// <c>POST api/site/leads</c> on a real SQL Server (opt-in, <c>STUDIO_INTEGRATION_DB</c>, a throwaway database: it creates its own
/// studios and leaves them): a request becomes one follow-up of its own studio that staff can see, however often it is sent.
/// </summary>
[Collection("SiteIntegration")]
public class SiteLeadIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Staff(long id) : ICurrentUserService
    {
        public long UserId => id;
        public long UserRoleId => 0;
        public Roles Role => Roles.Secretary;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }

    [Fact]
    public async Task A_new_visitor_becomes_a_customer_with_a_followup_that_staff_see()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (tenant, admin) = await NewStudioAsync();
        var secretary = await AddStaffAsync(tenant, admin, Roles.Secretary);

        var result = await SendAsync(tenant, Lead("09121110001"));

        Assert.True(result.Success, result.Message);
        await using var uow = NewUow(tenant);
        var family = await uow.Families.Include(x => x.Mother).SingleAsync();
        Assert.Equal(("نرگس احمدی", true, null), (family.Title, family.Active, family.FatherId));
        Assert.Equal(("نرگس", "احمدی", "09121110001"), (family.Mother.FirstName, family.Mother.LastName, family.Mother.Mobile));

        var mine = await new GetMyFollowupsForCurrentUserQueryHandler(uow, new Staff(secretary)).Handle(new(), default);
        var card = Assert.Single(mine.Data);
        Assert.Equal((result.Data.Id, "09121110001", true), (card.TrackId, card.FatherPhone, card.IsToday));
        Assert.Contains("کد پیگیری سایت: ST-1", card.Desc);

        var manage = await new GetTrackManageGridQueryHandler(uow, new Staff(secretary), new CustomerProfileAccess(uow, new Staff(secretary))).Handle(new GetTrackManageGridQuery { PendingOnly = true }, default);
        var row = Assert.Single(manage.Data.Items);
        Assert.Equal((result.Data.Id, ReceiveSiteLeadCommandHandler.TrackTypeTitle), (row.TrackId, row.TypeTitle));
        var grid = await new GetTrackGridQueryHandler(uow).Handle(new GetTrackGridQuery(), default);
        Assert.Equal(result.Data.Id, Assert.Single(grid.Items).TrackId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_known_mobile_opens_a_case_for_that_customer_and_changes_nothing_of_them(bool father)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (tenant, admin) = await NewStudioAsync();
        long familyId;
        await using (var uow = NewUow(tenant))
        {
            var person = new Person { FirstName = "مریم", LastName = "کریمی", Mobile = "09121110002", Gender = father ? Gender.Male : Gender.Female, CreatedById = admin };
            var family = new Family { Title = "خانواده کریمی", Address = "", Active = true, CreatedById = admin };
            if (father) family.Father = person; else family.Mother = person;
            uow.Families.Add(family);
            Assert.True((await uow.SaveChangesAsync(default)).Success);
            familyId = family.Id;
        }

        var result = await SendAsync(tenant, Lead("+98 912 111 0002"));

        Assert.True(result.Success, result.Message);
        await using var check = NewUow(tenant);
        Assert.Equal(familyId, (await check.Tracks.SingleAsync()).FamilyId);
        var kept = await check.Families.Include(x => x.Father).Include(x => x.Mother).SingleAsync();
        Assert.Equal(("خانواده کریمی", "مریم"), (kept.Title, (kept.Father ?? kept.Mother).FirstName));
    }

    [Fact]
    public async Task The_same_request_sent_many_times_at_once_is_one_case()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (tenant, _) = await NewStudioAsync();
        var lead = Lead("09121110003");

        var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(() => SendAsync(tenant, lead))));

        Assert.All(results, r => Assert.True(r.Success, r.Message));
        Assert.Single(results.Select(r => r.Data.Id).Distinct());
        await using var uow = NewUow(tenant);
        Assert.Equal((1, 1, 1), (await uow.Tracks.CountAsync(), await uow.Families.CountAsync(), await uow.SiteLeads.CountAsync()));

        // Staff removed the case: a late repeat does not bring it back.
        uow.Tracks.Remove(await uow.Tracks.SingleAsync());
        Assert.True((await uow.SaveChangesAsync(default)).Success);
        Assert.Equal(results[0].Data.Id, (await SendAsync(tenant, lead)).Data.Id);
        Assert.Equal(0, await uow.Tracks.CountAsync());
    }

    [Fact]
    public async Task Different_requests_of_one_new_mobile_at_once_share_the_customer_and_the_type()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (tenant, _) = await NewStudioAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => SendAsync(tenant, Lead("09121110004")))));

        Assert.All(results, r => Assert.True(r.Success, r.Message));
        await using var uow = NewUow(tenant);
        Assert.Equal((8, 1), (await uow.Tracks.CountAsync(), await uow.Families.CountAsync()));
        Assert.Equal(1, await uow.Items.CountAsync(x => x.Title == ReceiveSiteLeadCommandHandler.TrackTypeTitle));
    }

    [Fact]
    public async Task Studios_do_not_share_customers_or_requests()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (one, _) = await NewStudioAsync();
        var (two, _) = await NewStudioAsync();
        var lead = Lead("09121110005");

        var first = await SendAsync(one, lead);
        var second = await SendAsync(two, lead); // the same id and mobile in another studio

        Assert.True(first.Success && second.Success);
        Assert.NotEqual(first.Data.Id, second.Data.Id);
        await using var a = NewUow(one);
        await using var b = NewUow(two);
        Assert.NotEqual((await a.Families.SingleAsync()).Id, (await b.Families.SingleAsync()).Id);
        Assert.Equal(first.Data.Id, (await a.SiteLeads.SingleAsync()).TrackId);
        Assert.Equal(second.Data.Id, (await b.SiteLeads.SingleAsync()).TrackId);
        Assert.NotEqual((await a.Tracks.SingleAsync()).TypeId, (await b.Tracks.SingleAsync()).TypeId);
    }

    [Fact]
    public async Task The_person_in_charge_is_the_chosen_one_then_a_secretary_then_an_admin()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (tenant, admin) = await NewStudioAsync();
        Assert.Equal(admin, await AssigneeAsync());

        var secretary = await AddStaffAsync(tenant, admin, Roles.Secretary);
        Assert.Equal(secretary, await AssigneeAsync());

        var photographer = await AddStaffAsync(tenant, admin, Roles.Photographer);
        await using (var uow = NewUow(tenant))
        {
            uow.Settings.Add(new Setting { TenantId = tenant.CurrentTenant.TenantId, Key = SettingKeys.WebsiteLeadAssigneeUserId, Value = photographer.ToString() });
            Assert.True((await uow.SaveChangesAsync(default)).Success);
        }
        Assert.Equal(photographer, await AssigneeAsync());

        await DeactivateAsync(photographer);
        Assert.Equal(secretary, await AssigneeAsync());

        // Nobody left: refused, so that the website keeps the request, and nothing is half written.
        await DeactivateAsync(secretary);
        await DeactivateAsync(admin);
        await using var check = NewUow(tenant);
        var before = await check.Tracks.CountAsync();
        var refused = await SendAsync(tenant, Lead("09121110099"));
        Assert.Equal((false, ErrorType.Conflict), (refused.Success, refused.ErrorType));
        Assert.Equal(before, await check.Tracks.CountAsync());
        Assert.False(await check.Families.AnyAsync(x => x.Mother.Mobile == "09121110099"));

        async Task<long?> AssigneeAsync()
        {
            var result = await SendAsync(tenant, Lead("09121110006"));
            Assert.True(result.Success, result.Message);
            await using var uow = NewUow(tenant);
            return (await uow.TrackDetails.SingleAsync(x => x.TrackId == result.Data.Id)).NextTrackById;
        }
        async Task DeactivateAsync(long userId)
        {
            await using var uow = NewUow(tenant);
            (await uow.Users.SingleAsync(x => x.Id == userId)).Active = false;
            Assert.True((await uow.SaveChangesAsync(default)).Success);
        }
    }

    [Fact]
    public async Task A_renamed_type_is_kept_and_a_deleted_one_is_made_again()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (tenant, _) = await NewStudioAsync();
        var first = await TypeAsync();
        await using var uow = NewUow(tenant);
        var type = await uow.Items.SingleAsync(x => x.Id == first);
        type.Title = "سایت ما";
        Assert.True((await uow.SaveChangesAsync(default)).Success);
        Assert.Equal(first, await TypeAsync());

        uow.Items.Remove(type);
        Assert.True((await uow.SaveChangesAsync(default)).Success);
        var again = await TypeAsync();
        Assert.NotEqual(first, again);
        Assert.Equal(again, await TypeAsync());

        async Task<long> TypeAsync()
        {
            var result = await SendAsync(tenant, Lead("09121110007"));
            Assert.True(result.Success, result.Message);
            await using var check = NewUow(tenant);
            return (await check.Tracks.SingleAsync(x => x.Id == result.Data.Id)).TypeId;
        }
    }

    private static ReceiveSiteLeadCommand Lead(string mobile) => new()
    {
        Id = Guid.NewGuid(),
        ReferenceCode = "ST-1",
        Kind = "Consultation",
        Source = "Site",
        FullName = "نرگس احمدی",
        Mobile = mobile,
        Message = "سلام",
        CreatedAt = DateTimeOffset.UtcNow
    };

    private static async Task<Result<SiteLeadDto>> SendAsync(Tenant tenant, ReceiveSiteLeadCommand lead)
    {
        await using var uow = NewUow(tenant);
        return await new ReceiveSiteLeadCommandHandler(uow, tenant, TimeProvider.System, NullLogger<ReceiveSiteLeadCommandHandler>.Instance).Handle(lead, default);
    }

    private static async Task<(Tenant Tenant, long AdminId)> NewStudioAsync()
    {
        await using var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var domain = $"lead-{Guid.NewGuid():N}"[..20] + ".test";
        var created = await new CreateTenantCommandHandler(new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance), new Pbkdf2PasswordHasher())
            .Handle(new CreateTenantCommand("lead test", "09120000000", domain, "lead test", ""), default);
        Assert.True(created.Success, created.Message);
        var tenant = new Tenant(created.Data.TenantId);
        await using var uow = NewUow(tenant);
        return (tenant, await uow.Users.Where(x => x.UserName == "admin").Select(x => x.Id).SingleAsync());
    }

    private static async Task<long> AddStaffAsync(Tenant tenant, long adminId, Roles role)
    {
        await using var uow = NewUow(tenant);
        var user = new User
        {
            FirstName = role.ToString(), LastName = "test", Gender = Gender.Female, UserName = role + "-test", Password = "-", Active = true, CreatedById = adminId,
            UserRoles = [new UserRole { RoleId = (byte)role, Active = true, CreatedById = adminId }]
        };
        uow.Users.Add(user);
        var saved = await uow.SaveChangesAsync(default);
        Assert.True(saved.Success, saved.Message);
        return user.Id;
    }
}
