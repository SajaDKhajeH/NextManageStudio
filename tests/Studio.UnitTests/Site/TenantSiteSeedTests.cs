using Studio.Application.Features.Tenants.SeedData;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Site;

public class TenantSiteSeedTests
{
    [Fact]
    public async Task A_new_studio_gets_its_website_profile_the_four_paths_and_the_website_booking_method()
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();

        var seeded = await new TenantCreatedSeedData(uow, new Pbkdf2PasswordHasher(), 7).InsertAllAsync(default);

        Assert.True(seeded.Success);
        var profile = uow.SiteProfiles.Single();
        Assert.False(profile.Enabled);
        Assert.Equal(SitePaymentMode.NoPayment, profile.PaymentMode);
        Assert.Equal(["child", "family", "maternity", "portrait"], uow.BookingPatterns.OrderBy(x => x.Kind).Select(x => BookingPatternKinds.Key(x.Kind)));
        var method = uow.Items.Single(x => x.Title == TenantCreatedSeedData.WebsiteBookingMethodTitle);
        Assert.Equal((short)Categories.BookingMethod, method.CategoryId);
        Assert.Same(method, profile.WebsiteBookingMethod);
    }
}
