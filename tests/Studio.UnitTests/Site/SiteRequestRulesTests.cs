using Studio.Application.Features.Site.Admin;
using Studio.Domain.Entities;
using Xunit;

namespace Studio.UnitTests.Site;

public class SiteRequestRulesTests
{
    [Fact]
    public void Default_view_is_what_waits_for_a_person()
    {
        var s = SiteRequestRules.StatusesOf(null);
        Assert.Equal([BookingRequestStatus.PendingReview, BookingRequestStatus.NeedsReschedule], s);
        Assert.Equal(s, SiteRequestRules.StatusesOf(SiteRequestRules.Unreviewed));
    }

    [Fact]
    public void Holds_and_released_requests_are_never_listed()
    {
        foreach (var view in new[] { "unreviewed", "payment", "confirmed", "closed", "all", "nonsense" })
        {
            var s = SiteRequestRules.StatusesOf(view);
            Assert.DoesNotContain(BookingRequestStatus.Held, s);
            Assert.DoesNotContain(BookingRequestStatus.Released, s);
        }
    }

    [Theory]
    [InlineData(BookingRequestStatus.PendingReview, true, true, false)]
    [InlineData(BookingRequestStatus.NeedsReschedule, false, false, true)]
    [InlineData(BookingRequestStatus.Confirmed, false, false, false)]
    [InlineData(BookingRequestStatus.AwaitingPayment, false, false, false)]
    [InlineData(BookingRequestStatus.Rejected, false, false, false)]
    public void Only_a_receipt_waiting_for_review_can_be_approved_or_rejected(BookingRequestStatus s, bool approve, bool reject, bool resolve)
    {
        Assert.Equal(approve, SiteRequestRules.CanApprove(s));
        Assert.Equal(reject, SiteRequestRules.CanReject(s));
        Assert.Equal(resolve, SiteRequestRules.CanResolve(s));
    }

    [Fact]
    public void Every_listed_status_has_its_own_key()
    {
        var keys = SiteRequestRules.StatusesOf("all").Select(SiteRequestRules.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.DoesNotContain("other", keys);
    }
}
