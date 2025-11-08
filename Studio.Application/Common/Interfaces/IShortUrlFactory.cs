using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces;

public interface IShortUrlFactory
{
    string BuildUrl(Guid token, ShortUrlTypes shortUrlType);
}