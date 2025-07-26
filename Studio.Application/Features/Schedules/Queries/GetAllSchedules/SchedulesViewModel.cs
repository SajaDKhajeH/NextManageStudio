using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class SchedulesViewModel
{
    public Guid Id { get; set; }
    public int Hour => Time.Hours;
    public string ShortTime => Time.ToTime();
    public TimeSpan Time { get; set; }
    public string Desc { get; set; }
    public string FamilyTitle { get; set; }
    public string BaseFamilyTitle => FamilyTitle;
    public string Date { get; set; }
    public decimal BedPrice { get; set; }
    public Guid FamilyId { get; set; }
    public Guid? PhotographerId { get; set; }
    public string PhotographerName { get; set; }
    public string DurationText => Duration.ToTimeString();
    public int Duration { get; set; }
    public Guid? LocationId { get; set; }
    public string LocationTitle { get; set; }
    public Guid? TurnId { get; set; }
    public string TurnTitle { get; set; }
    public Guid? ProjectId { get; set; }
    public string ProjectTitle { get; set; }
}
