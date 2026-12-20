using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Serilog;
using Studio.Api;
using Studio.Api.Cors;
using Studio.Api.Extensions;
using Studio.Api.Extentions;
using Studio.Api.Middlewares;
using Studio.Api.Options;
using Studio.Infrastructure.Middlewares;
using Studio.Infrastructure.Persistence.Extensions;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// ===== Services (composition only — each layer owns its registrations) =====
builder.Services.AddControllers();
builder.Services
    .RegisterApplicationServices()
    .RegisterInfrastructureServices(builder.Configuration)
    .RegisterPersistenceServices(builder.Configuration)
    .RegisterApiServices();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Studio Core API", Version = "v1" });
    c.SwaggerDoc("public", new OpenApiInfo { Title = "Studio Public API", Version = "v1" });

    c.DocInclusionPredicate((docName, apiDesc) =>
        docName == "public" ? apiDesc.GroupName == "public" : apiDesc.GroupName != "public");
});

builder.Services.AddHealthChecks();
builder.Services.AddCustomRateLimiting();

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services));

var app = builder.Build();

if (app.Services.GetRequiredService<IOptions<Studio.Application.Common.SmsOptions>>().Value.RedirectToSupportChannel)
    app.Logger.LogWarning("Sms:RedirectToSupportChannel is on: no SMS reaches a phone, all go to the error-report chat");

// Gated by Database:MigrateOnStartup; throws (fail-fast) if a migration fails.
await app.Services.ApplyDatabaseMigrationsAsync();

// ===== HTTP pipeline (order matters) =====
app.UseSerilogRequestLogging();
app.UseMiddleware<TraceIdHeaderMiddleware>(); // X-Trace-Id on every response, to match an error report to the log
app.UseExceptionHandler();              // IExceptionHandler chain → ProblemDetails (Studio.Api/ExceptionHandling)

if (!app.Environment.IsDevelopment())
    app.UseHsts();
if (app.Services.GetRequiredService<IOptions<SecurityOptions>>().Value.EnforceHttpsRedirection)
    app.UseHttpsRedirection();

app.UseSecurityHeaders();

var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("fa") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("fa", "fa"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Studio Staff APIs");
        c.SwaggerEndpoint("/swagger/public/swagger.json", "Studio Public APIs");
    });
}

app.UseRouting();
app.UseCors(TenantCorsPolicyProvider.PolicyName); // after routing; answers preflights before tenant/auth checks
app.UseRateLimiter();                              // before tenant resolution so DB lookups are throttled too
app.ConfigureInfrastructureMiddlewares();          // tenant resolution — needs endpoint metadata (after UseRouting)
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<UserValidationMiddleware>();

app.UseLiveness();
app.UseHealthCheck();
app.MapControllers();

app.Run();
