using Studio.Application.Features.Surveys.Runtime;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Surveys;

public class SurveyPublicStatusTests
{
    private static readonly DateTime Now = new(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(SurveyInvitationStatus.Queued, 1, "sent")]
    [InlineData(SurveyInvitationStatus.Failed, 1, "sent")]
    [InlineData(SurveyInvitationStatus.Failed, -1, "expired")]
    [InlineData(SurveyInvitationStatus.Failed, null, "invalid")]
    [InlineData(SurveyInvitationStatus.Queued, null, "invalid")]
    [InlineData(SurveyInvitationStatus.Scheduled, 1, "invalid")]
    public void A_link_whose_sms_outcome_is_unknown_works_until_it_expires(SurveyInvitationStatus status, int? daysLeft, string expected)
    {
        var invitation = new SurveyInvitation { Status = status, ExpiresAtUtc = daysLeft is { } d ? Now.AddDays(d) : null };

        Assert.Equal(expected, SurveyPublicToken.StatusOf(invitation, Now));
    }
}
