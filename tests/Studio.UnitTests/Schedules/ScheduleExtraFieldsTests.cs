using Studio.Application.Features.Schedules.Commands.UpdateSchedule;
using System.Text.Json;

namespace Studio.UnitTests.Schedules;

/// <summary>
/// The appointment modal leaves booking method / minimum photo count out when it does not show them, so an update must
/// tell "not sent" (keep) from null (clear).
/// </summary>
public class ScheduleExtraFieldsTests
{
    private static UpdateScheduleCommand Parse(string json)
        => JsonSerializer.Deserialize<UpdateScheduleCommand>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));

    [Fact]
    public void Absent_fields_are_not_specified()
    {
        var command = Parse("""{"id":1}""");

        Assert.False(command.BookingMethodSpecified);
        Assert.False(command.MinimumPhotoCountSpecified);
    }

    [Fact]
    public void Sent_fields_are_specified_even_when_null()
    {
        var cleared = Parse("""{"id":1,"bookingMethodId":null,"minimumPhotoCount":null}""");
        Assert.True(cleared.BookingMethodSpecified && cleared.MinimumPhotoCountSpecified);

        var set = Parse("""{"id":1,"bookingMethodId":"7","minimumPhotoCount":20}""");
        Assert.Equal((7L, 20), (set.BookingMethodId, set.MinimumPhotoCount));
    }
}
