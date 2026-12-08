using Studio.Application.Dtos;
using System.Text.Json.Serialization;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerVM
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Family { get; set; }
    public string Code { get; set; }
    public string FatherMobile { get; set; }
    public string MotherMobile { get; set; }
    public List<ItemComboBoxDto> Types { get; set; }
    public long FamilyId { get; set; }
    public bool Urgent { get; set; }
    public decimal DebtAmount { get; set; }
    public bool Debt => DebtAmount > 0;
    public string Creator { get; set; }
    public string CreationDate { get; set; }
    public string CreationTime { get; set; }
    public long StatusId { get; set; }
    /// <summary>All matching projects of this step, including those cut off by TakePerStep.</summary>
    public int StepTotal { get; set; }
    public string Date { get; set; }
    //public int RemindDays => EndDateMiladi is DateTime endDate
    //    ? Math.Max(0, (endDate.Date - DateTime.Today).Days)
    //    : 0;

    //[JsonIgnore]
    //internal DateTime? EndDateMiladi { get; set; }
    [JsonIgnore]
    internal DateTime CreationDateTime { get; set; }

}
