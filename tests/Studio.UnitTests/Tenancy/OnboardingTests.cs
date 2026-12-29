using Studio.Application.Features.Onboarding;
using Studio.Application.Features.Tenants.SeedData;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Tenancy;

public class OnboardingTests
{
    private static readonly OnboardingSteps.Facts Complete = new(
        Locations: 1, Halls: 1, CashBanks: 1, PricedProducts: 1, Colleagues: 0, HasUpcomingShift: false, ProjectTypes: 0,
        SettingsSaved: false, HasContractTemplate: false, HasInvoiceTemplate: false, SmsApiKey: null, SmsSender: null, AutoOpenStopped: false);

    private static OnboardingStepDto Step(OnboardingStatusDto status, string key) => status.Steps.Single(x => x.Key == key);

    [Fact]
    public void Essentials_alone_make_the_studio_ready_and_end_the_automatic_opening()
    {
        var status = OnboardingSteps.Build(Complete);

        Assert.True(status.Ready);
        Assert.False(status.AutoOpen);
        Assert.Contains(status.Steps, x => !x.Essential && !x.Done);
    }

    public static TheoryData<OnboardingSteps.Facts> OneMissing() => new()
    {
        Complete with { Locations = 0 }, Complete with { Halls = 0 }, Complete with { CashBanks = 0 }, Complete with { PricedProducts = 0 }
    };

    [Theory]
    [MemberData(nameof(OneMissing))]
    public void Any_missing_essential_opens_the_page_until_the_studio_stops_it(OnboardingSteps.Facts facts)
    {
        var status = OnboardingSteps.Build(facts);
        Assert.False(status.Ready);
        Assert.True(status.AutoOpen);

        var stopped = OnboardingSteps.Build(facts with { AutoOpenStopped = true });
        Assert.False(stopped.Ready);
        Assert.False(stopped.AutoOpen);
    }

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("KavenegarApiKey", "KavenegarSender", false)] // what the seed writes
    [InlineData("real-key", "KavenegarSender", false)]
    [InlineData("real-key", "10004346", true)]
    public void The_seeded_sms_placeholder_is_not_an_account(string? key, string? sender, bool done)
        => Assert.Equal(done, Step(OnboardingSteps.Build(Complete with { SmsApiKey = key, SmsSender = sender }), OnboardingSteps.Sms).Done);

    [Fact]
    public async Task A_new_studio_starts_with_only_its_project_types_done()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        Assert.True((await new TenantCreatedSeedData(uow, new Pbkdf2PasswordHasher(), 1).InsertAllAsync(default)).Success);

        var status = (await new GetOnboardingStatusQueryHandler(uow, new ScheduleNotificationDoubles.Tenant()).Handle(new(), default)).Data;

        Assert.True(status.AutoOpen);
        Assert.Equal([OnboardingSteps.ProjectTypes], status.Steps.Where(x => x.Done).Select(x => x.Key));
    }

    [Fact]
    public async Task Status_counts_only_usable_rows()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        var closed = new Item("بسته") { TenantId = 1, CategoryId = (short)Categories.Location, Active = false };
        uow.Items.Add(closed);
        uow.Items.Add(new Item("سالن بدون لوکیشن") { TenantId = 1, CategoryId = (short)Categories.Hall, Active = true });
        uow.Items.Add(new Item("سالن لوکیشن بسته") { TenantId = 1, CategoryId = (short)Categories.Hall, Active = true, Parent = closed });
        uow.Products.Add(new Product { TenantId = 1, Title = "بدون قیمت" });
        uow.Products.Add(new Product { TenantId = 1, Title = "غیرفعال", SalePrice = 10, Active = false });

        var status = (await new GetOnboardingStatusQueryHandler(uow, new ScheduleNotificationDoubles.Tenant()).Handle(new(), default)).Data;

        Assert.All(status.Steps, x => Assert.False(x.Done, x.Key));
    }

    [Fact]
    public async Task A_new_studio_has_customer_tags_for_job_and_education()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        await new TenantCreatedSeedData(uow, new Pbkdf2PasswordHasher(), 7).InsertAllAsync(default);

        var groups = uow.TagGroups.OrderBy(x => x.Priority).ToList();
        Assert.Equal(["شغل خانم", "شغل آقا", "تحصیلات خانم", "تحصیلات آقا"], groups.Select(x => x.Title));
        Assert.All(groups, group =>
        {
            Assert.Equal(TagGroupTypes.Family, group.TagGroupType);
            Assert.Equal(7, group.TenantId);
            Assert.Matches("^#[0-9a-f]{6}$", group.Color);
            Assert.NotEmpty(group.Tags);
            Assert.All(group.Tags, x => Assert.Equal(7, x.TenantId));
            Assert.Equal(group.Tags.Count, group.Tags.Select(x => x.Title).Distinct().Count());
        });
    }

    [Fact]
    public async Task A_new_studio_has_values_in_the_simple_lists()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        await new TenantCreatedSeedData(uow, new Pbkdf2PasswordHasher(), 7).InsertAllAsync(default);

        foreach (var category in new[] { Categories.DiscoveryMethod, Categories.ScheduleCancelationReason, Categories.TrackType, Categories.TrackFailureReason })
        {
            var items = uow.Items.Where(x => x.CategoryId == (short)category).ToList();
            Assert.NotEmpty(items);
            Assert.All(items, x => Assert.True(x.Active && x.TenantId == 7));
            Assert.Equal(items.Count, items.Select(x => x.Priority).Distinct().Count());
            Assert.Equal(items.Count, items.Select(x => x.Title).Distinct().Count());
        }
    }
}
