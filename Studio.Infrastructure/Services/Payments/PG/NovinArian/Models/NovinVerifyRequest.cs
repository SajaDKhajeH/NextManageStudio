namespace Studio.Infrastructure.Services.Payments.PG.NovinArian.Models;

public class NovinVerifyRequest
{
    public string? CorporationPin { get; set; }
    public string? Token { get; set; }
}