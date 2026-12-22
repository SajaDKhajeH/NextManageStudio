using Studio.Application.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

public class SchedulesOfProjectViewModel
{
    public long Id { get; set; }
    public string ShortTime => Time?.ToTime();
    public TimeSpan? Time { get; set; }
    public string Date { get; set; }
    public string Creator { get; set; }
    public string CreationDateTime { get; set; }
    public bool IsCancel { get; set; }
    public long? CancelCauseId { get; set; }
    public string CancelDesc { get; set; }
    public decimal DepositAmount { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto PhototTopic { get; set; }
    public string Duration { get; set; }
    public ItemComboBoxDto Location { get; set; }
    public ItemComboBoxDto Hall { get; set; }
    public long FamilyId { get; set; }
    public long? ReservationPersonnelId { get; set; }
    public string ReservationPersonnelTitle { get; set; }
    /// <summary>Proposed responsibilities for the time this appointment becomes; only when the feature is on.</summary>
    public List<Features.Execution.ExecutionAssignmentDto> ExecutionAssignmentSuggestions { get; set; }
}
