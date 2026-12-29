namespace Studio.Domain.Entities.Projects;

/// <summary>
/// Design or editing work of one project time (photos, one film, album). The project's step says where the whole project
/// stands; these two say that this piece of it is finished, whatever the other times are waiting for.
/// </summary>
public interface IProjectWork
{
    long Id { get; }
    /// <summary>When the work was marked «انجام شد»; null = not marked. Never written by the project form.</summary>
    DateTime? DoneAtUtc { get; set; }
    long? DoneById { get; set; }
}
