using System.Text.Json;
using Studio.Application.Features.Site;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;

namespace Studio.UnitTests.Site;

public class SiteSampleChoiceTests
{
    [Fact]
    public void A_sample_a_request_chose_is_retired_not_deleted()
        => Assert.True(SiteMediaRules.RetiresInsteadOfDelete(SiteMediaPurpose.Sample, chosenByARequest: true));

    [Theory]
    [InlineData(SiteMediaPurpose.Sample, false)]
    [InlineData(SiteMediaPurpose.Logo, false)]
    [InlineData(SiteMediaPurpose.Logo, true)]
    public void Anything_else_is_deleted(SiteMediaPurpose purpose, bool chosen)
        => Assert.False(SiteMediaRules.RetiresInsteadOfDelete(purpose, chosen));

    [Fact]
    public void The_appointment_note_says_when_the_customer_picked_a_model()
    {
        Assert.Equal("ثبت از وب‌سایت · کد پیگیری AB12", SiteSampleChoice.ScheduleDescription("AB12", false));
        Assert.Contains("مدل انتخابی دارد", SiteSampleChoice.ScheduleDescription("AB12", true));
        Assert.StartsWith("ثبت از وب‌سایت · کد پیگیری AB12", SiteSampleChoice.ScheduleDescription("AB12", true));
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Fact]
    public void The_sample_id_is_read_from_the_submit_and_optional()
    {
        var id = Guid.NewGuid();
        var with = JsonSerializer.Deserialize<SiteSubmitData>($$"""{"clientRequestId":"{{Guid.NewGuid()}}","holdCode":"X","paymentMethod":"none","sampleId":"{{id}}"}""", Web);
        var without = JsonSerializer.Deserialize<SiteSubmitData>($$"""{"clientRequestId":"{{Guid.NewGuid()}}","holdCode":"X","paymentMethod":"none"}""", Web);

        Assert.Equal(id, with!.SampleId);
        Assert.Null(without!.SampleId);
    }
}
