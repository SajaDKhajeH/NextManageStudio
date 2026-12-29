namespace Studio.Domain.Entities.Projects;

/// <summary>A project went back to an earlier status or preparation step: who, why, and whether it was a correction. Never deleted.</summary>
public class ProjectReturn : BaseTenantEntity
{
    public const int ReasonMaxLength = 500;

    public long ProjectId { get; set; }
    public Project Project { get; set; }
    /// <summary>The project's own status, or the photo / video / album board.</summary>
    public ProductionTransitionKind Kind { get; set; }
    public long FromId { get; set; }
    /// <summary>Null = back to the free projects of a board.</summary>
    public long? ToId { get; set; }
    /// <summary>The titles of that day; a stage may be renamed later.</summary>
    public string FromTitle { get; set; }
    public string ToTitle { get; set; }
    public string Reason { get; set; }
    public bool IsCorrection { get; set; }
    public DateTime AtUtc { get; set; }
    /// <summary>When the project was back at the stage it had been sent back from, or further.</summary>
    public DateTime? EndedAtUtc { get; set; }
    public ICollection<ProjectCorrection> Corrections { get; set; } = new List<ProjectCorrection>();
}

/// <summary>The work a <see cref="ProjectReturn"/> sends back to its designer or editor; open until <see cref="DoneAtUtc"/>.</summary>
public class ProjectCorrection : BaseTenantEntity
{
    public long ProjectReturnId { get; set; }
    public ProjectReturn ProjectReturn { get; set; }
    public ProjectWorkKind Work { get; set; }
    public DateTime? DoneAtUtc { get; set; }
    public long? DoneById { get; set; }
}
