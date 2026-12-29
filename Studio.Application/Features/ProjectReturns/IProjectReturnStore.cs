using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectReturns;

/// <summary>Reads and adds <see cref="ProjectReturn"/> rows; changes are saved by the caller's unit of work.</summary>
public interface IProjectReturnStore
{
    void Add(ProjectReturn row);
    /// <summary>Tracked, with their corrections: the returns of the project that have not ended or still have an open correction.</summary>
    Task<List<ProjectReturn>> GetOpenAsync(long projectId, CancellationToken ct);
    /// <summary>Present order of the stages; a deleted one is missing.</summary>
    Task<Dictionary<long, int>> PrioritiesAsync(ProductionTransitionKind kind, IReadOnlyCollection<long> stageIds, CancellationToken ct);

    /// <summary>For each work the present order of the project status in which it is done; missing when no status is set for it.</summary>
    Task<Dictionary<ProjectWorkKind, int>> WorkStatusPrioritiesAsync(CancellationToken ct);

    /// <summary>Projects whose <paramref name="work"/> waits for a correction.</summary>
    Task<HashSet<long>> OpenCorrectionProjectsAsync(ProjectWorkKind work, CancellationToken ct);
    /// <summary>What the cards show. With <paramref name="work"/>, only what that board needs; without it, everything of the project.</summary>
    Task<Dictionary<long, ProjectReturnMarkDto>> MarksAsync(IReadOnlyCollection<long> projectIds, ProjectWorkKind? work, CancellationToken ct);
    /// <summary>Newest first. With <paramref name="works"/>, only the returns that concern one of those boards.</summary>
    Task<List<ProjectReturnDto>> HistoryAsync(long projectId, IReadOnlyCollection<ProjectWorkKind> works, CancellationToken ct);
    /// <summary>Open corrections, oldest first: all of them, or with <paramref name="workerId"/> only the ones that person is named for.</summary>
    Task<List<ProjectCorrectionDto>> OpenCorrectionsAsync(long? workerId, IReadOnlyCollection<long> deniedProjectTypeIds, CancellationToken ct);
    /// <summary>The active works of the project and who is named for each.</summary>
    Task<List<ProjectWorkPeopleDto>> WorksAsync(long projectId, CancellationToken ct);
}

/// <summary>The state of a card: the return that is still open (a correction first), and how often it happened.</summary>
public sealed class ProjectReturnMarkDto
{
    public int ReturnCount { get; set; }
    public int CorrectionCount { get; set; }
    /// <summary>Null when the project is back where it was, or was never sent back.</summary>
    public ProjectReturnDto Open { get; set; }
    /// <summary>The works that still wait for a correction.</summary>
    public List<ProjectWorkKind> OpenWorks { get; set; } = [];
}

public sealed class ProjectReturnDto
{
    public long Id { get; set; }
    /// <summary>1 = project status, 2 = photo board, 3 = video board, 4 = album board.</summary>
    public ProductionTransitionKind Kind { get; set; }
    public string From { get; set; }
    public string To { get; set; }
    public string Reason { get; set; }
    public bool IsCorrection { get; set; }
    /// <summary>Persian day and hour.</summary>
    public string On { get; set; }
    public string By { get; set; }
    public List<ProjectCorrectionStateDto> Works { get; set; } = [];
}

public sealed record ProjectCorrectionStateDto(ProjectWorkKind Work, string DoneOn, string DoneBy);

public sealed class ProjectCorrectionDto
{
    public long ProjectId { get; set; }
    public string Code { get; set; }
    public string Family { get; set; }
    public ProjectWorkKind Work { get; set; }
    public string From { get; set; }
    public string To { get; set; }
    public string Reason { get; set; }
    public string On { get; set; }
    public string By { get; set; }
    /// <summary>Who has to correct it; empty when nobody is named.</summary>
    public string Workers { get; set; }
}

public sealed record ProjectWorkPeopleDto(ProjectWorkKind Work, string Workers);
