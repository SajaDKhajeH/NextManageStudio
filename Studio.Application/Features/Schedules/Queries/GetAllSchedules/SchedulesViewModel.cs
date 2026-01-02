using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class SchedulesViewModel
{
    public long Id { get; set; }
    public int Hour => Time?.Hours ?? 0;
    public string ShortTime => Time?.ToTime();
    public TimeSpan? Time { get; set; }
    public string Desc { get; set; }
    public string FamilyTitle { get; set; }
    public string BaseFamilyTitle => FamilyTitle;
    public string Date { get; set; }
    public decimal BedPrice { get; set; }
    public long FamilyId { get; set; }
    public string DurationText => Duration.ToTimeString();
    public int Duration { get; set; }
    public long? LocationId { get; set; }
    public string LocationTitle { get; set; }
    public long? TurnId { get; set; }
    public string TurnTitle { get; set; }
    public long? ProjectId { get; set; }
    public string ProjectTitle { get; set; }
    public string PaidPriceInfo { get; set; }
    public bool IsDepositPaid { get; set; }
    public bool IsDepostNotifSent { get; set; }
}
