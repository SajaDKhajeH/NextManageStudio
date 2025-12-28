using Studio.Application.Dtos.ShortUrl;

namespace Studio.Application.Features.Families.Services;

public interface ISendNotificationService
{
    Task<Result> SendAsync(long familyId, CancellationToken ct);
    Task<Result<Result[]>> SendAllAsync(
        long[] familyIds,
        bool sendToMother, 
        bool sendToFather,
        string tempText, 
        decimal price,
        long? typeEntityId,
        ShortUrlPaymentInfo shortUrlPaymentInfo,
        CancellationToken ct);
}