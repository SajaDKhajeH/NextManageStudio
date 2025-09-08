namespace Studio.Domain.Entities;

public class ShortUrl : CreateableEntity
{
    public ShortUrl()
    {
        IsActive = true;
    }
    public ShortUrl(string token, string url, string jsonData, DateTime expiresAt) : this()
    {
        Token = token;
        Url = url;
        JsonData = jsonData;
        ExpiresAt = expiresAt;
    }
    public long TenantId { get; set; }
    public string Token { get; set; }
    public string Url { get; set; }
    public string JsonData { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string LastClickJsonInfo { get; set; }
    public DateTime? UsedAt { get; set; }
    public bool IsActive { get; set; }
}