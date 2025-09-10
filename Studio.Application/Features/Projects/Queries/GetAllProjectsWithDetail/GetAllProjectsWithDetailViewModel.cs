using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailVM : GetAllProjectsWithDetailForWorkerVM
{
    public string Designer { get; set; }
    public string DesignerStep { get; set; }
    public string Editor { get; set; }
    public string EditorStep { get; set; }
}