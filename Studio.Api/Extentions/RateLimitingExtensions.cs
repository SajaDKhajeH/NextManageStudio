using System.Threading.RateLimiting;

namespace Studio.Api.Extensions;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddCustomRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsync(
                    "{\"error\": \"Too many requests. Please try again later.\"}", cancellationToken: token);
            };

            options.AddPolicy("PublicApiKeyPolicy", httpContext =>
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
        });

        return services;
    }
}
