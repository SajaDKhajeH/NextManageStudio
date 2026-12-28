using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Domain.Entities.Projects;
using Studio.Domain.ValueObjects;

namespace Studio.UnitTests.Projects;

/// <summary>A project save never loses a team row (or its fee) that the user did not remove.</summary>
public class ProjectTeamRetentionTests
{
    private static ProjectStaff Row(long id, long userRoleId, decimal fee = 0)
        => new() { Id = id, TenantId = 1, ProjectTimeId = 5, StaffUserRoleId = userRoleId, Fee = new IranianMoney(fee, true) };

    private static ProjectTime Time(params ProjectStaff[] staffs) => new() { Id = 5, Staffs = staffs.ToList() };

    [Fact]
    public void Unsent_row_is_kept_with_its_fee_when_the_client_names_the_removed_ones()
    {
        var incoming = Time(Row(1, 10, 100));
        ProjectTeamRetention.KeepUnsent(Time(Row(1, 10, 100), Row(2, 20, 250), Row(3, 30)), incoming, [3], new HashSet<long> { 10, 20, 30 });

        Assert.Equal([1L, 2L], incoming.Staffs.Select(x => x.Id));
        Assert.Equal((20L, 250m), (incoming.Staffs.Last().StaffUserRoleId, incoming.Staffs.Last().Fee.Amount));
    }

    [Fact]
    public void Old_client_removes_only_what_its_form_could_show()
    {
        var incoming = Time();
        ProjectTeamRetention.KeepUnsent(Time(Row(1, 10), Row(2, 20, 250)), incoming, null, new HashSet<long> { 10 });

        Assert.Equal(2, Assert.Single(incoming.Staffs).Id);
    }

    [Fact]
    public void Sent_row_wins_over_the_stored_one()
    {
        var incoming = Time(Row(1, 10, 300));
        ProjectTeamRetention.KeepUnsent(Time(Row(1, 10, 100)), incoming, [], new HashSet<long>());

        Assert.Equal(300m, Assert.Single(incoming.Staffs).Fee.Amount);
    }
}
