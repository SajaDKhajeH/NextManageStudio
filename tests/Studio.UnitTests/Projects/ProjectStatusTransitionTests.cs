using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Projects;

/// <summary>APP-106: the failed fields and the FailedFinished status always change together.</summary>
public class ProjectStatusTransitionTests
{
    private static readonly ProjectStatus Open = new() { Id = 1, Active = true, StepKey = ProjectStatuses.ReadyForWorking };
    private static readonly ProjectStatus Done = new() { Id = 2, Active = true, StepKey = ProjectStatuses.SuccessFinished };
    private static readonly ProjectStatus Failed = new() { Id = 3, Active = true, StepKey = ProjectStatuses.FailedFinished };
    private static readonly ProjectStatus Inactive = new() { Id = 4, Active = false, StepKey = ProjectStatuses.Undefined };

    [Fact]
    public void MarkFailed_sets_status_and_reason_once()
    {
        var p = new Project { StatusId = Open.Id };

        Assert.Null(p.MarkFailed(Failed, 9, "x"));
        Assert.Equal((Failed.Id, true, 9L, "x"), (p.StatusId, p.IsFailed, p.FailedReasonId!.Value, p.FailedDesc));
        Assert.NotNull(p.MarkFailed(Failed, 9, "again"));
    }

    [Fact]
    public void Reopen_clears_failed_fields_and_leaves_failed_status()
    {
        var p = new Project { StatusId = Open.Id };
        p.MarkFailed(Failed, 9, "x");

        Assert.Null(p.ReopenFromFailed(Open));
        Assert.Equal((Open.Id, false, (long?)null, (string)null), (p.StatusId, p.IsFailed, p.FailedReasonId, p.FailedDesc));
        Assert.NotNull(p.ReopenFromFailed(Open)); // not failed any more
    }

    [Fact]
    public void ChangeStatus_refuses_failed_inactive_and_same_status()
    {
        var p = new Project { StatusId = Open.Id };

        Assert.NotNull(p.ChangeStatus(Failed));
        Assert.NotNull(p.ChangeStatus(Inactive));
        Assert.NotNull(p.ChangeStatus(Open));
        Assert.Equal(Open.Id, p.StatusId);
        Assert.Null(p.ChangeStatus(Done));
        Assert.Equal(Done.Id, p.StatusId);
    }

    [Fact]
    public void Leaving_failed_through_ChangeStatus_clears_the_failed_fields()
    {
        var p = new Project { StatusId = Open.Id };
        p.MarkFailed(Failed, 9, "x");

        Assert.Null(p.ChangeStatus(Open));
        Assert.False(p.IsFailed);
        Assert.Null(p.FailedReasonId);
    }
}
