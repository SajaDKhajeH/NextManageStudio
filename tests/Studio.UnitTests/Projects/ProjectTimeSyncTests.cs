using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Domain.Entities.Projects;

namespace Studio.UnitTests.Projects;

/// <summary>APP-100: removing a project time during an update must not throw.</summary>
public class ProjectTimeSyncTests
{
    // Distinct dates: ProjectTime overrides Equals with field (not id) equality (DOM-05).
    private static ProjectTime Time(long id) => new() { Id = id, ProjectId = 1, Date = $"1405/08/{10 + id:00}" };

    // EF materializes collection navigations as HashSet<T> with reference equality.
    private static ICollection<ProjectTime> Tracked(params ProjectTime[] times)
        => new HashSet<ProjectTime>(times, ReferenceEqualityComparer.Instance);

    [Fact]
    public void Removing_one_of_two_times_works_on_a_hash_set()
    {
        ICollection<ProjectTime> current = Tracked(Time(1), Time(2));

        var removed = ProjectTimeSync.RemoveMissing(current, [Time(2)]);

        Assert.Equal(1, removed);
        Assert.Equal([2L], current.Select(x => x.Id));
    }

    [Fact]
    public void New_times_do_not_keep_old_ones()
    {
        ICollection<ProjectTime> current = Tracked(Time(1), Time(2));

        ProjectTimeSync.RemoveMissing(current, [Time(0)]); // a brand-new time has id 0

        Assert.Empty(current);
    }

    [Fact]
    public void Unchanged_set_removes_nothing()
    {
        ICollection<ProjectTime> current = Tracked(Time(1), Time(2));

        Assert.Equal(0, ProjectTimeSync.RemoveMissing(current, [Time(1), Time(2)]));
        Assert.Equal(2, current.Count);
    }

    /// <summary>
    /// Removing while enumerating throws for a List (how new projects build their times) — on .NET 8 a HashSet, which EF
    /// uses for loaded navigations, tolerates it. The helper is safe for both.
    /// </summary>
    [Fact]
    public void In_place_removal_throws_on_a_list_but_the_helper_does_not()
    {
        ICollection<ProjectTime> list = new List<ProjectTime> { Time(1), Time(2) };
        Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var t in list)
                if (t.Id == 1) list.Remove(t);
        });

        ICollection<ProjectTime> list2 = new List<ProjectTime> { Time(1), Time(2) };
        Assert.Equal(1, ProjectTimeSync.RemoveMissing(list2, [Time(2)]));
        Assert.Equal([2L], list2.Select(x => x.Id));
    }
}
