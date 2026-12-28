using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>Keeps an album the same row when its project is saved, so what refers to it (pay) stays attached.</summary>
public static class ProjectAlbumIdentity
{
    /// <summary>
    /// An album sent without an id (a page cached before ids were sent) takes the stored albums that nobody named, in order.
    /// An id that is not of this time counts as none.
    /// </summary>
    public static void Match(ProjectTime stored, ProjectTime incoming)
    {
        var free = (stored?.Albums ?? []).Where(x => !x.Deleted && x.Id != 0).Select(x => x.Id).Order().ToList();
        var unnamed = new List<ProjectAlbum>();
        foreach (var album in incoming.Albums ?? [])
            if (album.Id == 0 || !free.Remove(album.Id))
                unnamed.Add(album);
        foreach (var album in unnamed)
        {
            album.Id = free.FirstOrDefault();
            free.Remove(album.Id);
        }
    }
}
