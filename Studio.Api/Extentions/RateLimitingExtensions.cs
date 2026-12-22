using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Studio.Api.Filter;
using Studio.Api.Options;
using System.Threading.RateLimiting;

namespace Studio.Api.Extensions;

/// <summary>Rate-limiter policy names used with <c>[EnableRateLimiting(...)]</c>.</summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Public tenant API (<c>api/public/*</c>), partitioned by client address: the <c>x-api-key</c> is unverified here
    /// (SEC-S02). The studio's own budget is applied after tenant resolution by <see cref="PublicTenantRateLimitAttribute"/>.
    /// </summary>
    public const string PublicApi = "PublicApiPolicy";

    /// <summary>Booking website (<c>api/site/*</c>): reading; partitioned by client address like the two below.</summary>
    public const string SiteRead = "SiteReadPolicy";

    /// <summary>Booking website: captcha, sending and checking a code.</summary>
    public const string SiteOtp = "SiteOtpPolicy";

    /// <summary>Booking website: holding a slot, submitting a booking, starting a payment.</summary>
    public const string SiteSubmit = "SiteSubmitPolicy";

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
        services.AddOptions<PublicApiRateLimitOptions>()
            .BindConfiguration(PublicApiRateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<SiteRateLimitOptions>()
            .BindConfiguration(SiteRateLimitOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<PublicTenantRateLimiter>();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // RFC 7807 body. `title` is what the Web Forms pages display (apiErrorMessage → json.title);
            // the legacy `error` member is kept for existing public-API clients.
            options.OnRejected = (context, token) => new ValueTask(WriteRejectionAsync(context.HttpContext, context.Lease, token));

            AddAddressPolicy<PublicApiRateLimitOptions>(options, RateLimitPolicies.PublicApi, x => (x.AddressPermitLimit, x.WindowSeconds));
            AddAddressPolicy<SiteRateLimitOptions>(options, RateLimitPolicies.SiteRead, x => (x.ReadPermitLimit, x.ReadWindowSeconds));
            AddAddressPolicy<SiteRateLimitOptions>(options, RateLimitPolicies.SiteOtp, x => (x.OtpPermitLimit, x.WriteWindowSeconds));
            AddAddressPolicy<SiteRateLimitOptions>(options, RateLimitPolicies.SiteSubmit, x => (x.SubmitPermitLimit, x.WriteWindowSeconds));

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

    private static void AddAddressPolicy<TOptions>(
        Microsoft.AspNetCore.RateLimiting.RateLimiterOptions limiter, string policy, Func<TOptions, (int Permits, int Seconds)> limits)
        where TOptions : class
        => limiter.AddPolicy(policy, httpContext =>
        {
            var (permits, seconds) = limits(httpContext.RequestServices.GetRequiredService<IOptions<TOptions>>().Value);
            return RateLimitPartition.GetSlidingWindowLimiter(ClientAddress.PartitionKey(httpContext), _ => Window(permits, seconds));
        });

    internal static SlidingWindowRateLimiterOptions Window(int permitLimit, int windowSeconds) => new()
    {
        PermitLimit = permitLimit,
        Window = TimeSpan.FromSeconds(windowSeconds),
        SegmentsPerWindow = 4,
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        QueueLimit = 0
    };

    /// <summary>
    /// 429 with an RFC 7807 body. <c>title</c> is what the Web Forms pages display (apiErrorMessage → json.title); the
    /// legacy <c>error</c> member is kept for existing public-API clients.
    /// </summary>
    internal static Task WriteRejectionAsync(HttpContext http, RateLimitLease lease, CancellationToken ct)
    {
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        if (lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = TooManyRequestsTitle,
            Type = "https://tools.ietf.org/html/rfc6585#section-4"
        };
        problem.Extensions["error"] = "Too many requests. Please try again later.";

        return http.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", ct);
    }
}
