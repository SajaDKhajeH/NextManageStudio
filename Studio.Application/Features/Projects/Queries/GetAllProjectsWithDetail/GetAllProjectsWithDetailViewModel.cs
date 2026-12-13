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
    public bool CanViewCustomerProfile { get; set; }
    public string Designer { get; set; }
    public string DesignerStep { get; set; }
    public string Editor { get; set; }
    public string EditorStep { get; set; }
    public string AlbumDesigner { get; set; }
    public decimal SumPayments { get; set; }
    public decimal SumInvoices { get; set; }
    /// <summary>Finance V3: this project only (&gt; 0 remaining, &lt; 0 prepayment). The card shows it when present.</summary>
    public decimal? ProjectBalance { get; set; }
    /// <summary>Finance V3: the customer's total debt (all projects).</summary>
    public decimal? CustomerDebt { get; set; }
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