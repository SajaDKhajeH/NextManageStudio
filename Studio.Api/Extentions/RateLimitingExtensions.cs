using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Studio.Api.Options;
using System.Threading.RateLimiting;

namespace Studio.Api.Extensions;

/// <summary>Rate-limiter policy names used with <c>[EnableRateLimiting(...)]</c>.</summary>
public static class RateLimitPolicies
{
    /// <summary>Public tenant API (<c>api/public/*</c>), partitioned by <c>x-api-key</c>.</summary>
    public const string PublicApiKey = "PublicApiKeyPolicy";

    /// <summary>Login / captcha / OTP endpoints, partitioned by client IP (SEC-A02).</summary>
    public const string Auth = "AuthPolicy";

    /// <summary>Token refresh and sign-out; its own budget so an office behind one NAT keeps its login budget.</summary>
    public const string Session = "SessionPolicy";

    /// <summary>Release note export for production's sync; partitioned by client IP.</summary>
    public const string ReleaseSync = "ReleaseSyncPolicy";

    /// <summary>Anonymous customer survey page (<c>SurveyPublic/*</c>); partitioned by client IP.</summary>
    public const string SurveyPublic = "SurveyPublicPolicy";

    /// <summary>Filing an error report; partitioned by client IP (the per-user quota is in the handler).</summary>
    public const string SupportTicket = "SupportTicketPolicy";
}

public static class RateLimitingExtensions
{
    private const string TooManyRequestsTitle = "تعداد درخواست‌ها بیش از حد مجاز است. لطفاً کمی بعد دوباره تلاش کنید.";

    public static IServiceCollection AddCustomRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<AuthRateLimitOptions>()
            .BindConfiguration(AuthRateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // RFC 7807 body. `title` is what the Web Forms pages display (apiErrorMessage → json.title);
            // the legacy `error` member is kept for existing public-API clients.
            options.OnRejected = async (context, token) =>
            {
                var http = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = TooManyRequestsTitle,
                    Type = "https://tools.ietf.org/html/rfc6585#section-4"
                };
                problem.Extensions["error"] = "Too many requests. Please try again later.";

                await http.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", token);
            };

            options.AddPolicy(RateLimitPolicies.PublicApiKey, httpContext =>
            {
                var apiKey = httpContext.Request.Headers["x-api-key"].ToString();
                var key = string.IsNullOrEmpty(apiKey)
                    ? httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown"
                    : apiKey;

                return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 60,
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 4,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                });
            });

            // The token is the only credential here, so guessing is throttled hard per client address.
            options.AddPolicy(RateLimitPolicies.SurveyPublic, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            // A whole studio is one address, so this only stops floods; uploads are the cost.
            options.AddPolicy(RateLimitPolicies.SupportTicket, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromMinutes(10),
                        SegmentsPerWindow = 5,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.ReleaseSync, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 12,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.Session, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 120,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }));

            // One budget per client IP across all Authentication/* actions, so an attacker cannot multiply it by
            // rotating endpoints. Partitioned by the connection address only — never by request data.
            options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
            {
                var settings = httpContext.RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;
                var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetSlidingWindowLimiter(ip, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = settings.PermitLimit,
                    Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                    SegmentsPerWindow = 4,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                });
            });
        });

        return services;
    }
}
