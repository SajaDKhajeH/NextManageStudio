namespace Studio.Api.Options;

/// <summary>Set on the server (environment / secret configuration), never in a committed appsettings file.</summary>
public sealed class ReleaseNotesOptions
{
    public const string SectionName = "ReleaseNotes";
    public const int MinCiKeyLength = 32;

    /// <summary>Secret shared with the CI job. Empty = the CI endpoints reject every request.</summary>
    public string CiKey { get; set; } = "";
}
