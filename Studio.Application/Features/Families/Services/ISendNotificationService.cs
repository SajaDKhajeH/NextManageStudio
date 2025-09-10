using Studio.Application.Dtos.ShortUrl;
using Studio.Application.Notifications.Placeholders;

namespace Studio.Application.Features.Families.Services;

public interface ISendNotificationService
{
    Task<Result> SendAsync(long familyId, CancellationToken cancellationToken);
    Task<Result<Result[]>> SendAllAsync(long[] familyIds, bool sendToMother, bool sendToFather, string tempText, 
        decimal price,
        ShortUrlPaymentInfo shortUrlPaymentInfo, CancellationToken cancellationToken);
}