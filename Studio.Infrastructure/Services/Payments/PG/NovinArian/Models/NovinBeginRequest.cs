namespace Studio.Infrastructure.Services.Payments.PG.NovinArian.Models;

public class NovinBeginRequest
{
    public string CorporationPin { get; set; }
    public string TerminalId { get; set; }
    public long Amount { get; set; }
    public string OrderId { get; set; }
    public string CallBackUrl { get; set; }
    public string AdditionalData { get; set; } = "";
    public string Originator { get; set; } = "";
}