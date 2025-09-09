using Studio.Application.Common;
using Studio.Application.Common.Exceptions;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Repositories;
using System.Text.Json;

namespace Studio.Infrastructure.Persistence.Repositories;

public class ShortUrlRepo(IStudioUnitOfWork uow,
    IShortUrlFactory urlFactory,
    ICurrentTenantService currentTenantService
    ) : IShortUrlRepo
{
    public async Task<string> GenerateUrlAsync<T>(T data, CancellationToken cancellationToken)
    {
        var token = Guid.NewGuid();
        var url = urlFactory.BuildUrl(token);
        var jsonData = JsonSerializer.Serialize(data);
        var shortUrl = new ShortUrl(
            token.ToString(),
            url,
            jsonData,
            DateTime.Now.AddMonths(6),
            currentTenantService.CurrentTenant.TenantId
        );
        uow.ShortUrls.Add(shortUrl);
        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
            throw new GenerateShortUrlException(result.Message);

        return url;
    }
}