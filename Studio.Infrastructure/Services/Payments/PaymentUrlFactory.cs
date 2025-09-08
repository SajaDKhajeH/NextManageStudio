using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Services.Payments;


public class ShortUrlFactory(IHttpContextAccessor? httpContextAccessor) : IShortUrlFactory
{
    public string BuildUrl(Guid token)
    {
        var http = httpContextAccessor?.HttpContext;
        if (http is null)
            return $"/r?r={token}";

        var request = http.Request;
        var host = $"{request.Scheme}://{request.Host}";
        return $"{host}/r?r={token}";
    }
}
