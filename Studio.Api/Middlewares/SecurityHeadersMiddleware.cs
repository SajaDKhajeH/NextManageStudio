namespace Studio.Api.Middlewares;

/// <summary>
/// Adds baseline security response headers for a JSON API. Registered via <see cref="HttpResponse.OnStarting(Func{Task})"/>
/// so the headers survive the exception handler clearing the response.
/// </summary>
internal sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    // Strict CSP for API responses; Swagger UI (Development only) needs scripts/styles, so it is exempt.
    private const string ApiContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        var isSwagger = context.Request.Path.StartsWithSegments("/swagger");

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            if (!isSwagger)
                headers.ContentSecurityPolicy = ApiContentSecurityPolicy;
            headers.Remove("X-Powered-By");
            return Task.CompletedTask;
        });

        return next(context);
    }
}

internal static class SecurityHeadersApplicationBuilderExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
        => app.UseMiddleware<SecurityHeadersMiddleware>();
}
