using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities;

public class OnlinePayment : CreateableEntity
{
    public OnlinePayment(long familyId,
        long? shortUrlId,
        decimal price,
        bool isToman,
        string clientJsonInfo,
        ClientPlatform clientPlatform)
    {
        Guid = Guid.NewGuid();
        FamilyId = familyId;
        ShortUrlId = shortUrlId;
        Price = price;
        ClientJsonInfo = clientJsonInfo;
        ClientPlatform = clientPlatform;
        PriceUnit = isToman ? "IRT" : "IRR";
    }
    public Guid Guid { get; set; }
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? ShortUrlId { get; set; }
    public ShortUrl ShortUrl { get; set; }
    public decimal Price { get; set; }
    public ClientPlatform ClientPlatform { get; set; }
    public bool IsToman { get; set; }
    public string ClientJsonInfo { get; set; }
    public string Description { get; set; } = default!;
    public int? Code { get; set; }
    public string Authority { get; set; }
    public decimal? Fee { get; set; }
    public string Message { get; set; }
    public DateTime? VerifyTime { get; set; }
    public bool VerifySuccess { get; set; }
    public string? VerifiedRefId { get; set; }
    public DateTime? VerifiedTime { get; set; }
    public bool VerifiedSuccess { get; set; }
    public string VerifiedMessage { get; set; }
    public string ResponseContent { get; set; }
    public string PriceUnit { get; private set; }
}