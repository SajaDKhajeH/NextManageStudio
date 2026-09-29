namespace Studio.Application.Features.Schedules.Commands.CreateApointment;

public class CreateApointmentCommand : IRequest<Result<long>>
{
    public string Date { get; set; }
    public TimeSpan? Time { get; set; }
    public int Duration { get; set; }
    public string Desc { get; set; }
    public string Title { get; set; }
    public string Mobile { get; set; }
    public decimal DepositPrice { get; set; }
}