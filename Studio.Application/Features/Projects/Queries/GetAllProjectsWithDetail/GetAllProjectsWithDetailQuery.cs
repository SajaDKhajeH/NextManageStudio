namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQuery : IRequest<Result<GetAllProjectsWithDetailVM>>
{
    /// <summary>Jalali date (yyyy/MM/dd): keeps projects with a time on or after it (and on or before <see cref="EndDate"/>).</summary>
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    /// <summary><c>photo</c>, <c>video</c> or <c>album</c>: projects that have that work but nobody assigned to it.</summary>
    public string MissingAssignment { get; set; }
    public long? FamilyId { get; set; }
    public long? ProjectTypeId { get; set; }
    public long? DesignerId { get; set; }
    public long? AlbumDesignerId { get; set; }
    public long? EditorId { get; set; }
    public long? VideographerId { get; set; }
    public long? DesignerStep { get; set; }
    public long? EditorStep { get; set; }
    public long? AlbumStep { get; set; }
    public long? CreatorId { get; set; }
    public bool OnlyIndeptedFamilies { get; set; }
    public bool OnlyForce { get; set; }
    public bool RulesNotAgreed { get; set; }
    public bool RulesSmsNotSent { get; set; }
    public string FilterText { get; set; }
    public int? Take { get; set; }
    /// <summary>Rows to skip after sorting (server-side paging, used with <see cref="Take"/>).</summary>
    public int? Skip { get; set; }
    public int? StatusId { get; set; }
    public string SortBy { get; set; }
}
