using Studio.Application.Dtos;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerProjectTimes;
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
    /// <summary>Only for who may open the customer's file (<see cref="CanViewCustomerProfile"/>); null for everybody else.</summary>
    public long? FamilyId { get; set; }
    public bool CanViewCustomerProfile { get; set; }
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
    // The work of this board that the user may see: all of it for the office, else their own and the unassigned.
    /// <summary>Times of the project with such work, and how many of them are finished.</summary>
    public int TimeCount { get; set; }
    public int DoneTimeCount { get; set; }
    /// <summary>Nearest delivery date among the unfinished work, e.g. 1405/04/15.</summary>
    public string DeliveryDate { get; set; }
    public bool Overdue { get; set; }
    /// <summary>Photo board only: chosen photos of all those times; null when no time has a number.</summary>
    public int? SelectedPhotoCount { get; set; }
    /// <summary>Null when the project never went back. A waiting correction puts the card at the top of its step.</summary>
    public ProjectReturnMarkDto Returns { get; set; }
    /// <summary>Those times with the details of their work, by day, and the number of times that belong to somebody else.</summary>
    public List<WorkerTimeDto> Times { get; set; }
    public int OtherTimes { get; set; }
    //public int RemindDays => EndDateMiladi is DateTime endDate
    //    ? Math.Max(0, (endDate.Date - DateTime.Today).Days)
    //    : 0;

    //[JsonIgnore]
    //internal DateTime? EndDateMiladi { get; set; }
    [JsonIgnore]
    internal DateTime CreationDateTime { get; set; }

}
