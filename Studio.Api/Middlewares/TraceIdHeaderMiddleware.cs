namespace Studio.Api.Middlewares;

/// <summary>
/// Puts the request's trace identifier on every response. Set as the response starts, so it also survives the
/// exception handler clearing the headers.
/// </summary>
public sealed class TraceIdHeaderMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Trace-Id";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = context.TraceIdentifier;
            return Task.CompletedTask;
        });
        return next(context);
    }
}
