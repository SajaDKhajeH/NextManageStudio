using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Domain.Entities.Projects;
using Studio.Shared.Constants;

namespace Studio.UnitTests.Projects;

/// <summary>Lock of appointment-linked project time fields: persisted setting mapping and the update rule.</summary>
public class ScheduleLinkedTimeLockTests
{
    private static readonly HashSet<long> Active = [9, 3, 1];

    private static ProjectTime Time(long id, long? scheduleId = null, int? duration = 60) => new()
    {
        Id = id, ScheduleId = scheduleId, Date = "1405/01/10", Time = new TimeSpan(10, 0, 0),
        LocationId = 1, HallId = 2, Duration = duration
    };

    [Fact]
    public void Setting_is_off_when_missing_and_round_trips_both_values()
    {
        Assert.False(StudioSettingsStore.Map(new Dictionary<string, string>()).ProjectRegistration.LockScheduleLinkedTimeFields);
        Assert.False(StudioSettingsStore.FormDefaults(new Dictionary<string, string>()).LockScheduleLinkedTimeFields);

        var on = new Dictionary<string, string> { [SettingKeys.LockScheduleLinkedTimeFields] = "1" };
        Assert.True(StudioSettingsStore.Map(on).ProjectRegistration.LockScheduleLinkedTimeFields);
        Assert.True(StudioSettingsStore.FormDefaults(on).LockScheduleLinkedTimeFields);
        Assert.NotEqual(StudioSettingsStore.Version(new Dictionary<string, string>()), StudioSettingsStore.Version(on));
    }

    [Fact]
    public void Unchanged_protected_values_and_other_edits_pass()
    {
        var persisted = new[] { Time(1, scheduleId: 9), Time(2) };
        var incoming = new List<ProjectTime> { Time(1), Time(2) };
        incoming[1].Date = "1405/02/01"; // the manual time is free

        Assert.True(ScheduleLinkedTimeLock.CheckUpdate(persisted, incoming, Active).Success);
    }

    [Theory]
    [InlineData("date")]
    [InlineData("time")]
    [InlineData("location")]
    [InlineData("hall")]
    [InlineData("duration")]
    public void Changing_a_protected_field_of_a_linked_time_is_rejected(string field)
    {
        var persisted = new[] { Time(1, scheduleId: 9) };
        var changed = Time(1);
        switch (field)
        {
            case "date": changed.Date = "1405/01/11"; break;
            case "time": changed.Time = new TimeSpan(11, 0, 0); break;
            case "location": changed.LocationId = 5; break;
            case "hall": changed.HallId = 5; break;
            default: changed.Duration = 90; break;
        }

        var result = ScheduleLinkedTimeLock.CheckUpdate(persisted, [changed], Active);

        Assert.False(result.Success);
        Assert.Equal(ScheduleLinkedTimeLock.ChangeMessage, result.Message);
    }

    [Fact]
    public void Removing_or_replacing_a_linked_time_is_rejected()
    {
        var persisted = new[] { Time(1, scheduleId: 9) };

        Assert.False(ScheduleLinkedTimeLock.CheckUpdate(persisted, [], Active).Success);
        Assert.False(ScheduleLinkedTimeLock.CheckUpdate(persisted, [Time(0)], Active).Success); // same values, new id
    }

    [Fact]
    public void A_cancelled_or_deleted_appointment_releases_its_time()
    {
        var persisted = new[] { Time(1, scheduleId: 9) };
        var edited = Time(1);
        edited.Date = "1405/05/05";

        Assert.True(ScheduleLinkedTimeLock.CheckUpdate(persisted, [edited], new HashSet<long>()).Success); // edit
        Assert.True(ScheduleLinkedTimeLock.CheckUpdate(persisted, [], new HashSet<long>()).Success); // delete
    }

    [Fact]
    public void Appointment_values_replace_the_time_values()
    {
        var schedule = new Studio.Domain.Entities.Schedule { Date = "1405/02/02", Time = new TimeSpan(14, 0, 0), HallId = 8, Duration = 45 };
        var time = Time(0);

        ScheduleLinkedTimeLock.ApplySchedule(time, schedule, 4);

        Assert.Equal(("1405/02/02", new TimeSpan(14, 0, 0), 4L, 8L, 45), (time.Date, time.Time!.Value, time.LocationId, time.HallId, time.Duration));
    }

    [Fact]
    public void No_duration_and_zero_duration_are_the_same()
    {
        Assert.True(ScheduleLinkedTimeLock.CheckUpdate([Time(1, 9, duration: null)], [Time(1, duration: 0)], Active).Success);
    }
}

public class ScheduleLinkedTimeLockRoundTripTests
{
    private static readonly HashSet<long> Active = [9, 3, 1];

    [Fact]
    public void A_linked_time_survives_the_editor_round_trip_unchanged()
    {
        // Persisted as the appointment flows write it, returned as GetProject maps it, sent back by the editor.
        var persisted = new ProjectTime
        {
            Id = 7, ScheduleId = 3, Date = "1405/01/10", Time = new TimeSpan(10, 30, 0),
            LocationId = 1, HallId = 2, Duration = 60
        };
        var sent = new ProjectTimeModel
        {
            Id = 7, Date = persisted.Date, Time = persisted.Time!.Value.ToString(@"hh\:mm"), Duration = 60,
            Location = new Studio.Application.Dtos.ItemComboBoxDto { Id = 1, Title = "" },
            Hall = new Studio.Application.Dtos.ItemComboBoxDto { Id = 2, Title = "" }
        };

        var built = ProjectTimeBuilder.Build(5, 1, [sent], [], false);

        Assert.True(ScheduleLinkedTimeLock.CheckUpdate([persisted], built, Active).Success);
    }

    [Fact]
    public void Unpadded_dates_and_seconds_do_not_cause_a_false_rejection()
    {
        var a = new ProjectTime { Id = 1, ScheduleId = 1, Date = "1405/1/5", Time = new TimeSpan(9, 0, 30), LocationId = 1, HallId = 2 };
        var b = new ProjectTime { Id = 1, Date = "1405/01/05", Time = new TimeSpan(9, 0, 0), LocationId = 1, HallId = 2 };

        Assert.True(ScheduleLinkedTimeLock.CheckUpdate([a], [b], Active).Success);
    }
}
