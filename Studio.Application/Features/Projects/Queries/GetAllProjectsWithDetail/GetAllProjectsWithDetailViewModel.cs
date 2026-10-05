using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailVM
{
    public List<GetAllProjectsWithDetailItem> Projects { get; set; }
    public int Count { get; set; }
}
public class GetAllProjectsWithDetailItem : GetAllProjectsWithDetailForWorkerVM
{
    public string Designer { get; set; }
    public string DesignerStep { get; set; }
    public string Editor { get; set; }
    public string EditorStep { get; set; }
    public string AlbumDesigner { get; set; }
    public decimal SumPayments { get; set; }
    public decimal SumInvoices { get; set; }
    public GetAllProjectsWithDetailProjectTimeModel LastTime { get; set; }
}
public class GetAllProjectsWithDetailProjectTimeModel
{
    public string Date { get; set; }
    public string Time { get; set; }
    public int PhotoCount { get; set; }
    public ItemComboBoxDto VideoType { get; set; }
    public ItemComboBoxDto AlbumType { get; set; }
    public ItemComboBoxDto Location { get; set; }
    public ItemComboBoxDto Hall { get; set; }
    public List<ItemComboBoxDto> Staffs { get; set; }
}