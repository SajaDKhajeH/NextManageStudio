using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Services;

/// <summary>
/// Reads the caller's address and user agent from the current request. The address is the connection's remote address;
/// forwarding headers are only honoured if the host's forwarded-headers middleware has already applied them.
/// </summary>
public sealed class ClientInfoAccessor(IHttpContextAccessor httpContextAccessor) : IClientInfoAccessor
{
    public string? IpAddress => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }
}
