using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

public class SchedulesOfProjectViewModel
{
    public Guid Id { get; set; }
    public string ShortTime => Time?.ToTime();
    public TimeSpan? Time { get; set; }
    public string Date { get; set; }
    public string Creator { get; set; }
    public string CreationDateTime { get; set; }
    public bool IsCancel { get; set; }
    public Guid? CancelCauseId { get; set; }
    public string CancelDesc { get; set; }
}
