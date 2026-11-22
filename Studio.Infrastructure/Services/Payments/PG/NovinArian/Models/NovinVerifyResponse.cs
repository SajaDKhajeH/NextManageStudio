namespace Studio.Infrastructure.Services.Payments.PG.NovinArian.Models;

public class NovinVerifyResponse
{
    public int Status { get; set; }
    public long RRN { get; set; }
    public string? Token { get; set; }
}