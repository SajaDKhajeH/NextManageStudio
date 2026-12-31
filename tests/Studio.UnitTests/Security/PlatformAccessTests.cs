using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Api;
using Studio.Api.Authorization;
using Studio.Api.Constants.Authentication;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Tenants;
using Studio.Application.Features.Tenants.Commands.UpdateTenant;
using Studio.Application.Features.Tenants.MoneyUnit;
using Studio.Application.Features.Tenants.Queries.GetTenant;
using Studio.Domain.Entities;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Security;

public class PlatformAccessTests
{
    [Theory]
    [InlineData("SystemAdmin", "-1", true, false)] // platform account: platform data only, no studio data
    [InlineData("Admin", "7", false, true)]        // studio admin: no platform access
    public async Task Platform_accounts_and_studio_staff_do_not_overlap(string role, string userRoleId, bool platform, bool staff)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(StudioPolicies.Configure);
        await using var provider = services.BuildServiceProvider();
        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, role), new Claim(StudioClaimTypes.UserRoleId, userRoleId)], "test"));

        Assert.Equal(platform, (await authorization.AuthorizeAsync(user, StudioPolicies.PlatformAdmin)).Succeeded);
        Assert.Equal(staff, (await authorization.AuthorizeAsync(user, StudioPolicies.Staff)).Succeeded);
    }

    [Fact]
    public void Role_name_is_the_same_in_token_and_policy()
        => Assert.Equal(AuthRolesConstants.SystemAdmin, PlatformOptions.RoleName);

    [Fact]
    public void Platform_accounts_are_read_from_configuration_by_the_real_registrations()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Platform:Admins:0:UserName"] = "owner" })
            .Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration);
        services.RegisterApiServices();
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IOptionsMonitor<PlatformOptions>>().CurrentValue.Find("owner"));
    }

    private sealed class Hasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;

        public PasswordVerificationOutcome Verify(string storedHash, string providedPassword)
            => storedHash == Hash(providedPassword) ? PasswordVerificationOutcome.Success
                : storedHash == providedPassword ? PasswordVerificationOutcome.SuccessRehashNeeded
                : PasswordVerificationOutcome.Failed;
    }

    private sealed class Tokens : ITokenIssuer
    {
        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => $"{user.UserName}:{role.Name}";
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc)
            => throw new NotSupportedException();
    }

    private sealed class Monitor(PlatformOptions value) : IOptionsMonitor<PlatformOptions>
    {
        public PlatformOptions CurrentValue => value;
        public PlatformOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<PlatformOptions, string?> listener) => null;
    }

    [Theory]
    [InlineData("hash:secret", "secret", true)]
    [InlineData("hash:secret", "wrong", false)]
    [InlineData("secret", "secret", false)] // a clear-text password in configuration is never accepted
    public async Task Platform_login_needs_the_hashed_password_and_touches_no_studio_data(
        string configured, string provided, bool allowed)
    {
        var options = new PlatformOptions { Admins = { new() { UserName = "owner", PasswordHash = configured } } };
        // No unit of work or login audit: a platform login must not read or write the studio's database.
        var handler = new AuthenticationQueryHandler(null!, new Hasher(), new Tokens(), null!,
            NullLogger<AuthenticationQueryHandler>.Instance, new Monitor(options), null!, null!, null!,
            Microsoft.Extensions.Options.Options.Create(new LoginThrottleOptions()), null!, SessionDoubles.Issuer(), null!, null!,
            Microsoft.Extensions.Options.Options.Create(new PasswordChangeOptions()), null!);

        var result = await handler.Handle(new LoginQuery("OWNER", provided, ""), default);

        Assert.Equal(allowed, result.Success);
        if (allowed)
            Assert.Equal("owner:SystemAdmin", result.Data.Token);
    }

    private sealed class CurrentTenant(int id) : ICurrentTenantService
    {
        TenantContext ICurrentTenantService.CurrentTenant => new() { TenantId = id };
    }

    private sealed class Directory : ITenantDirectory
    {
        public List<string> Evicted { get; } = [];
        public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken ct) => throw new NotSupportedException();
        public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<TenantContext?> FindActiveByWebsiteAsync(string host, CancellationToken ct) => throw new NotSupportedException();
        public void Evict(string apiKey, params string[] domainNames) => Evicted.AddRange(domainNames);
    }

    private static Tenant Row(int id, string domain) => new()
    {
        Id = id, DomainName = domain, ApiKey = "key" + id, FullName = "f", BusinessName = "b", Mobile = "09120000000",
        WebsiteUrl = "", Active = true
    };

    private static MoneyUnitChanges Money(IStudioUnitOfWork uow) => new(uow, new FakeMoneyUnitStore(), new NoAlertSignal());

    private static UpdateTenantCommand Edit(int id, string domain, bool active = true)
        => new(id, "نام", "09121111111", domain, "آتلیه", null!, "021", "تهران", null!, null!, null!, active);

    private static async Task<(Result<int> Result, Tenant Tenant, Directory Directory)> Update(UpdateTenantCommand command)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        uow.Tenants.Add(Row(1, "own.test"));
        uow.Tenants.Add(Row(2, "two.test"));
        var directory = new Directory();
        var result = await new UpdateTenantCommandHandler(uow, new CurrentTenant(1), directory, Money(uow), NullLogger<UpdateTenantCommandHandler>.Instance).Handle(command, default);
        return (result, uow.Tenants.FirstOrDefault(x => x.Id == command.Id)!, directory);
    }

    [Fact]
    public async Task Editing_a_tenant_saves_the_profile_and_drops_its_cached_lookups()
    {
        var (result, tenant, directory) = await Update(Edit(2, "new.test", active: false));

        Assert.True(result.Success);
        Assert.Equal(("new.test", false, "", "key2"), (tenant.DomainName, tenant.Active, tenant.WebsiteUrl, tenant.ApiKey));
        Assert.Equal(["two.test", "new.test"], directory.Evicted);
    }

    [Theory]
    [InlineData(2, "https://www.OWN.test", true, ErrorType.Conflict)] // another tenant's domain, written differently
    [InlineData(1, "own.test", false, ErrorType.Validation)]           // deactivating the tenant we came through
    [InlineData(1, "moved.test", true, ErrorType.Validation)]          // moving it
    [InlineData(9, "nine.test", true, ErrorType.NotFound)]
    public async Task Edits_that_would_break_access_are_refused(int id, string domain, bool active, ErrorType expected)
    {
        var (result, _, directory) = await Update(Edit(id, domain, active));

        Assert.Equal(expected, result.ErrorType);
        Assert.Empty(directory.Evicted);
    }

    private static async Task<(Result<int> Result, Tenant Tenant, Directory Directory)> UpdateBooking(string booking1, string booking2, int id, string domain, string? booking, string website = "")
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var one = Row(1, "own.test"); one.BookingUrl = booking1;
        var two = Row(2, "two.test"); two.BookingUrl = booking2;
        uow.Tenants.Add(one);
        uow.Tenants.Add(two);
        var directory = new Directory();
        var command = new UpdateTenantCommand(id, "نام", "09121111111", domain, "آتلیه", website, "021", "تهران", null!, null!, null!, true, booking);
        var result = await new UpdateTenantCommandHandler(uow, new CurrentTenant(1), directory, Money(uow), NullLogger<UpdateTenantCommandHandler>.Instance).Handle(command, default);
        return (result, uow.Tenants.First(x => x.Id == id), directory);
    }

    [Theory]
    [InlineData("site.test", "SITE.test", ErrorType.Conflict)]       // another studio's booking website, written differently
    [InlineData("-", "two.test", ErrorType.Conflict)]                // another studio's panel domain
    [InlineData("-", "https://www.own.test/", ErrorType.Conflict)]   // its own panel domain
    [InlineData("-", "http://", ErrorType.Validation)]               // not an address
    public async Task A_booking_address_that_would_confuse_two_studios_is_refused(string booking2, string booking, ErrorType expected)
    {
        var (result, tenant, directory) = await UpdateBooking("-", booking2, 1, "own.test", booking);

        Assert.Equal(expected, result.ErrorType);
        Assert.Equal("-", tenant.BookingUrl);
        Assert.Empty(directory.Evicted);
    }

    [Fact]
    public async Task A_new_booking_website_is_saved_and_both_old_and_new_addresses_are_dropped_from_the_cache()
    {
        var (result, tenant, directory) = await UpdateBooking("old.test", "-", 1, "own.test", "https://New.test");

        Assert.True(result.Success);
        Assert.Equal("https://New.test", tenant.BookingUrl);
        Assert.Equal(["own.test", "own.test", "old.test", "https://New.test"], directory.Evicted);
    }

    /// <summary>The form as it was before the field existed sends none: booking must go on.</summary>
    [Fact]
    public async Task A_form_that_does_not_know_the_booking_address_leaves_it_and_an_empty_one_removes_it()
    {
        var (_, kept, _) = await UpdateBooking("book.test", "-", 1, "own.test", null, "https://studio.test");
        Assert.Equal(("book.test", "https://studio.test"), (kept.BookingUrl, kept.WebsiteUrl));

        var (_, removed, directory) = await UpdateBooking("book.test", "-", 1, "own.test", " ");
        Assert.Equal("", removed.BookingUrl);
        Assert.Contains("book.test", directory.Evicted);
    }

    [Theory]
    [InlineData(null, "1365/04/21")]          // a form that does not know the field
    [InlineData("", null)]                    // cleared
    [InlineData("1370/01/02", "1370/01/02")]
    public async Task The_owners_birth_date_is_kept_removed_or_replaced(string? sent, string? expected)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var row = Row(1, "own.test"); row.BirthDate = TenantBirthDate.Parse("1365/04/21");
        uow.Tenants.Add(row);

        var result = await new UpdateTenantCommandHandler(uow, new CurrentTenant(1), new Directory(), Money(uow), NullLogger<UpdateTenantCommandHandler>.Instance)
            .Handle(Edit(1, "own.test") with { BirthDate = sent! }, default);

        Assert.True(result.Success);
        Assert.Equal(expected, TenantBirthDate.Format(uow.Tenants.First(x => x.Id == 1).BirthDate));
    }

    [Theory]
    [InlineData("1", false, "0")]
    [InlineData("0", true, "1")]
    [InlineData("0", null, "0")]    // a form that does not know the field
    [InlineData(null, true, "1")]   // a studio without the row counts in rial
    [InlineData(null, false, null)]
    public async Task The_unit_of_the_edited_studio_changes_and_no_other_one(string? stored, bool? sent, string? expected)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        uow.Tenants.Add(Row(1, "own.test"));
        uow.Tenants.Add(Row(2, "two.test"));
        uow.Settings.Add(new Setting { TenantId = 1, Key = SettingKeys.IsToman, Value = "own" });
        if (stored is not null)
            uow.Settings.Add(new Setting { TenantId = 2, Key = SettingKeys.IsToman, Value = stored });

        var result = await new UpdateTenantCommandHandler(uow, new CurrentTenant(1), new Directory(), Money(uow), NullLogger<UpdateTenantCommandHandler>.Instance)
            .Handle(Edit(2, "two.test") with { IsToman = sent }, default);

        Assert.True(result.Success);
        Assert.Equal(expected, uow.Settings.SingleOrDefault(x => x.TenantId == 2)?.Value);
        Assert.Equal("own", uow.Settings.Single(x => x.TenantId == 1).Value);
        Assert.Equal(expected == "1", (await new GetTenantQueryHandler(uow).Handle(new GetTenantQuery(2), default)).Data.IsToman);
    }

    [Fact]
    public async Task The_studios_own_website_is_not_compared_with_other_studios_but_has_to_be_an_address()
    {
        var (shared, _, _) = await UpdateBooking("-", "two-book.test", 1, "own.test", null, "https://two-book.test");
        Assert.True(shared.Success);

        var (unusable, _, _) = await UpdateBooking("-", "-", 1, "own.test", null, "http://");
        Assert.Equal(ErrorType.Validation, unusable.ErrorType);
    }

    [Fact]
    public async Task A_legacy_duplicate_does_not_block_editing_other_fields_but_cannot_be_repeated_elsewhere()
    {
        // Both studios already carry the same address on the server: editing one of them without touching it still works.
        var (result, _, _) = await UpdateBooking("dup.test", "dup.test", 1, "own.test", "dup.test");
        Assert.True(result.Success);

        var (renamed, _, _) = await UpdateBooking("dup.test", "dup.test", 1, "own.test", "DUP.test");
        Assert.Equal(ErrorType.Conflict, renamed.ErrorType);
    }

    [Fact]
    public async Task A_panel_domain_cannot_be_moved_onto_a_studios_booking_website()
    {
        // Studio 2 changes its panel domain to the address studio 1 uses for its booking website.
        var (result, _, _) = await UpdateBooking("www.site.test", "-", 2, "SITE.test", "-");

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task One_request_cannot_set_the_booking_website_and_the_new_panel_domain_to_the_same_address()
    {
        // Studio 2 (not the one we came through) changes both fields at once; neither exists in the database yet.
        var (result, tenant, _) = await UpdateBooking("-", "-", 2, "new.test", "https://www.New.test/");

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Equal("two.test", tenant.DomainName);
    }
}
