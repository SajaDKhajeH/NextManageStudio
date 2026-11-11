namespace Studio.Application.Features.Schedules.Commands.CreateApointment;

public class CreateApointmentCommand : IRequest<Result<long>>
{
    public string Date { get; set; }
    public TimeSpan? Time { get; set; }
    public int Duration { get; set; }
    public string Desc { get; set; }
    public string Title { get; set; }
    public string Mobile { get; set; }
    /// <summary>
    /// Deposit the website says it collected. <b>Not trusted</b> (SEC-S01): shown on the booking for staff to verify,
    /// never written to the ledger. Kept for contract compatibility with existing tenant websites.
    /// </summary>
    public decimal DepositPrice { get; set; }
}