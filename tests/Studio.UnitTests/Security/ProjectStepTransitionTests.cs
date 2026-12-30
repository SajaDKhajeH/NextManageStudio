using Studio.Application.Common;
using Studio.Application.Features.ProjectWorker;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

namespace Studio.UnitTests.Security;

/// <summary>SEC-F03: the checklist path enforces the same transition rules as the step board.</summary>
public class ProjectStepTransitionTests
{
    private static GetWorkerStepsDto Step(long id, int priority)
        => new() { Id = id, Priority = priority, Title = $"step {id}" };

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

    /// <summary>The one tick of the access window: seeing a step is using it.</summary>
    [Theory]
    [InlineData("1+ 2- 3+ 4+", new long[] { 1, 3, 4 })]
    [InlineData("1+ 2+", new long[] { 1, 2, 3, 4 })]    // 3 and 4 were added after the access was set
    [InlineData("1- 2+", new long[] { 2, 3, 4 })]
    [InlineData("1- 2-", new long[0])]                  // no step of this board, so not the new ones either
    [InlineData("9+", new long[0])]                     // a step that is not active any more
    [InlineData("", new long[0])]
    public void Steps_a_user_sees(string ticks, long[] expected)
        => Assert.Equal(expected, StepAccess.Visible([1, 2, 3, 4],
            ticks.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToDictionary(x => long.Parse(x[..^1]), x => x[^1] == '+')));

    [Theory]
    [InlineData(new long[0], 5, false, true)]     // unassigned project
    [InlineData(new long[] { 5 }, 5, false, true)] // assigned worker
    [InlineData(new long[] { 7 }, 5, false, false)]// someone else's project
    [InlineData(new long[] { 7 }, 5, true, true)]  // core staff
    public void Assignment(long[] assigned, long userId, bool isStaffTeam, bool expected)
        => Assert.Equal(expected, ProjectStepTransition.MayWorkOn(assigned, userId, isStaffTeam));
}
