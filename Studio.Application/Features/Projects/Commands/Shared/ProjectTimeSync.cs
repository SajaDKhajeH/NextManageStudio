using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>Synchronizes a project's tracked times with the times of an update request (APP-100).</summary>
public static class ProjectTimeSync
{
    /// <summary>
    /// Removes the tracked times whose id is not among <paramref name="incoming"/> (new times have id 0 and match nothing).
    /// Iterates a snapshot: EF materializes the navigation as a <c>HashSet</c>, and removing from it while enumerating it
    /// threw "Collection was modified" on every edit that deleted a time. Returns how many were removed.
    /// </summary>
    public static int RemoveMissing(ICollection<ProjectTime> current, IReadOnlyCollection<ProjectTime> incoming)
    {
        var removed = current.Where(o => incoming.All(n => n.Id != o.Id)).ToList();
        foreach (var time in removed)
            current.Remove(time);
        return removed.Count;
    }
}
