namespace Studio.Application.Features.ReleaseNotes.Sync;

/// <summary>
/// Section <c>ReleaseNotes</c>. Stage is the master: it only needs <see cref="SyncKey"/> and serves its notes to production.
/// Production sets <see cref="SourceOptions.BaseUrl"/> (the stage API) and the same key; from then on it copies the texts from
/// stage and refuses edits of its own. Neither set: the environment manages its notes alone, as before.
/// </summary>
public sealed class ReleaseNoteSyncOptions
{
    public const string SectionName = "ReleaseNotes";
    public const string KeyHeaderName = "X-Release-Sync-Key";
    public const int MinKeyLength = 32;

    /// <summary>Shared secret of the export endpoint; a long random value, set in the server's own configuration.</summary>
    public string SyncKey { get; set; }

    public SourceOptions Source { get; set; } = new();

    /// <summary>True on an environment that copies its notes from another one (production).</summary>
    public bool IsReplica => !string.IsNullOrWhiteSpace(Source?.BaseUrl);

    /// <summary>True when this environment may serve its notes to a replica.</summary>
    public bool CanExport => !IsReplica && (SyncKey?.Length ?? 0) >= MinKeyLength;

    public sealed class SourceOptions
    {
        public string BaseUrl { get; set; }
    }
}
