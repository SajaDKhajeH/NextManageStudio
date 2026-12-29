namespace Studio.Domain.Enums;

/// <summary>The work of one preparation board. Values are persisted: never renumber.</summary>
public enum ProjectWorkKind : byte
{
    Photo = 1,
    Video = 2,
    Album = 3,
}
