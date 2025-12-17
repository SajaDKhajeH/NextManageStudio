namespace Studio.Shared.PG;

public class PGVerifyResponseData
{
    public bool FinalSuccess { get; set; }
    public string? FinalMessage { get; set; }
    public string? RefId { get; set; }
    public string? Code { get; set; }
    public string? ResponseContent { get; set; }
    public string? DateTime { get; set; }
    public string? Transaction { get; set; }
    public string? Description { get; set; }
    public string? Price { get; set; }
    public bool IsFromWebsite { get; set; }
}
