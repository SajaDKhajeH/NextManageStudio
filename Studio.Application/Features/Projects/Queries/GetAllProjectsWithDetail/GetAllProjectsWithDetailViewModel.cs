using System.Text.Json.Serialization;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailViewModel
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Family { get; set; }
    public bool Urgent { get; set; }
    public decimal DebtAmount { get; set; }
    public bool Debt => DebtAmount > 0;
    public string Date { get; set; }
    public string Creator { get; set; }
    public string CreationDate { get; set; }
    public string CreationTime { get; set; }
    public long StatusId { get; set; }
    public string Designer { get; set; }
    public string DesignerStep { get; set; }
    public string Editor { get; set; }
    public string EditorStep { get; set; }
    public int RemindDays => (int)(EndDateMiladi.Date - DateTime.Now.Date).TotalDays;
    [JsonIgnore]
    public DateTime EndDateMiladi { get; set; }
}