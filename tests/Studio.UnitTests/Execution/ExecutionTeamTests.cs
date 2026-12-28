using Studio.Application.Features.Execution;

namespace Studio.UnitTests.Execution;

public class ExecutionTeamTests
{
    [Fact]
    public void Column_order_round_trips_and_refuses_unknown_keys()
    {
        List<string> order = ["execution:12", "legacy:4"];

        Assert.True(ExecutionOrder.IsValid(order));
        Assert.Equal(order, ExecutionOrder.Read(ExecutionOrder.Write(order)));
        Assert.False(ExecutionOrder.IsValid(["legacy:4", "legacy:4"]));
        Assert.False(ExecutionOrder.IsValid(["other:1"]));
        Assert.Null(ExecutionOrder.Write([]));
    }

    [Fact]
    public void Jalali_dates_compare_as_text()
    {
        Assert.Equal("1405/01/09", ExecutionRules.Normalize("1405/1/9"));
        Assert.Equal((12, 0), (PerformanceReport.ActivityId("a-12"), PerformanceReport.ActivityId("s-12")));
    }
}
