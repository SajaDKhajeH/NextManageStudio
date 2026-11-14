using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Studio.Shared.Attributes;
using System.Net;
using System.Net.Mime;
using System.Text.Json;

namespace Studio.Api.Extentions;

public static class ApplicationBuilderExtensions
{
    internal static void UseLiveness(this WebApplication app)
    {
        app.MapGet("/live", async context =>
        {
            context.Response.ContentType = MediaTypeNames.Application.Json;
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { status = "ok" }));
        }).WithMetadata(new AllowAnonymousTenantAttribute()).AllowAnonymous();
    }
    public static void UseHealthCheck(this WebApplication app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = async (context, report) =>
            {
                try
                {
                    var environment = context.RequestServices.GetRequiredService<IHostEnvironment>();
                    var result = JsonSerializer.Serialize(
                        new
                        {
                            version = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TAG"))
                                ? "v1.0.0"
                                : Environment.GetEnvironmentVariable("TAG"),
                            enviroment = environment.EnvironmentName,
                            status = report.Status.ToString(),
                            monitors = report.Entries.Select(e =>
                                new { key = e.Key, value = Enum.GetName(typeof(HealthStatus), e.Value.Status) })
                        });
                    context.Response.ContentType = MediaTypeNames.Application.Json;
                    await context.Response.WriteAsync(result);
                }
                catch (Exception e)
                {
                    context.Response.ContentType = MediaTypeNames.Application.Json;
                    context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    await context.Response.WriteAsync($"Bad Health Check : {e.Message}");
                }
            }
        }).WithMetadata(new AllowAnonymousTenantAttribute()).AllowAnonymous();
    }
}