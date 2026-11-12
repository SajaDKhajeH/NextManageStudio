namespace Studio.Domain.Entities;

public class ShortUrl : BaseTenantEntity // DOM-01
{
    public ShortUrl()
    {
        IsActive = true;
    }

    public ShortUrl(string token,
        string url,
        string jsonData,
        DateTime expiresAt,
        int tenantId,
        ShortUrlTypes shortUrlType,
        long? typeEntityId) : this()
    {
        Token = token;
        Url = url;
        JsonData = jsonData;
        ExpiresAt = expiresAt;
        TenantId = tenantId;
        ShortUrlType = shortUrlType;
        TypeEntityId = typeEntityId;
    }

    public string Token { get; set; }
    public string Url { get; set; }
    public string JsonData { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string LastClickJsonInfo { get; set; }
    public DateTime? UsedAt { get; set; }
    public bool IsActive { get; set; }
    public ShortUrlTypes ShortUrlType { get; set; }
    public long? TypeEntityId { get; set; }
}