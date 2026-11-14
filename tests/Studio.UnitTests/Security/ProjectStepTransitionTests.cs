using Studio.Application.Common;
using Studio.Application.Features.ProjectWorker;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

namespace Studio.UnitTests.Security;

/// <summary>SEC-F03: the checklist path enforces the same transition rules as the step board.</summary>
public class ProjectStepTransitionTests
{
    private static GetWorkerStepsDto Step(long id, int priority, bool canGoNext = true)
        => new() { Id = id, Priority = priority, Title = $"step {id}", CanGoNext = canGoNext, CanGoPre = true };

    private static readonly List<GetWorkerStepsDto> Steps = [Step(1, 10), Step(2, 20), Step(3, 30), Step(4, 40)];

    [Fact]
    public void Moving_to_a_later_permitted_step_is_allowed()
        => Assert.True(ProjectStepTransition.CheckForwardMove(Steps, 1, 3).Success);

    [Fact]
    public void A_target_outside_the_users_steps_is_invalid()
        => Assert.Equal(ErrorType.Validation, ProjectStepTransition.CheckForwardMove(Steps, 1, 99).ErrorType);

    [Fact]
    public void A_current_step_the_user_cannot_see_is_forbidden()
        => Assert.Equal(ErrorType.Forbidden, ProjectStepTransition.CheckForwardMove(Steps, 99, 3).ErrorType);

    [Theory]
    [InlineData(3, 3)]
    [InlineData(3, 1)]
    public void Checklists_only_move_forward(long current, long target)
        => Assert.Equal(ErrorType.Validation, ProjectStepTransition.CheckForwardMove(Steps, current, target).ErrorType);

    [Fact]
    public void Current_step_without_go_next_permission_is_forbidden()
    {
        List<GetWorkerStepsDto> steps = [Step(1, 10, canGoNext: false), Step(2, 20)];
        Assert.Equal(ErrorType.Forbidden, ProjectStepTransition.CheckForwardMove(steps, 1, 2).ErrorType);
    }

    [Fact]
    public void A_skipped_step_without_go_next_permission_blocks_the_jump()
    {
        List<GetWorkerStepsDto> steps = [Step(1, 10), Step(2, 20, canGoNext: false), Step(3, 30)];
        Assert.Equal(ErrorType.Forbidden, ProjectStepTransition.CheckForwardMove(steps, 1, 3).ErrorType);
        Assert.True(ProjectStepTransition.CheckForwardMove(steps, 1, 2).Success); // landing on it is fine
    }

    [Theory]
    [InlineData(new long[0], 5, false, true)]     // unassigned project
    [InlineData(new long[] { 5 }, 5, false, true)] // assigned worker
    [InlineData(new long[] { 7 }, 5, false, false)]// someone else's project
    [InlineData(new long[] { 7 }, 5, true, true)]  // core staff
    public void Assignment(long[] assigned, long userId, bool isStaffTeam, bool expected)
        => Assert.Equal(expected, ProjectStepTransition.MayWorkOn(assigned, userId, isStaffTeam));
}
