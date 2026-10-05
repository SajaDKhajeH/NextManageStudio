using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using Studio.Api;
using Studio.Api.Extensions;
using Studio.Api.Extentions;
using Studio.Api.Middlewares;
using Studio.Infrastructure.Middlewares;
using Studio.Infrastructure.Persistence;
using System.Diagnostics;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
{
    builder.Services.RegisterApplicationServices()
                    .RegisterInfrastructureServices(builder.Configuration)
                    .RegisterPersistenceServices(builder.Configuration)
                    .RegisterApiServices(builder.Configuration);
}
// Add Localization Services
//builder.Services.AddLocalization(options => options.ResourcesPath = "Resources"); // Resource files location

// Configure Serilog for file logging
var appDirectory = AppContext.BaseDirectory; // Application base directory
var logPath = Path.Combine(appDirectory, "logs");
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
    .MinimumLevel.Override("System", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .WriteTo.File
    (
        $@"{logPath}\app-log-.txt",
        rollingInterval: RollingInterval.Day,
        fileSizeLimitBytes: 4 * 1024 * 1024,
        rollOnFileSizeLimit: true,
        retainedFileCountLimit: 4,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"
    ).CreateLogger();

builder.Host.UseSerilog();
builder.Services.AddSingleton<Serilog.ILogger>(Log.Logger);


builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Studio Core API", Version = "v1" });
    c.SwaggerDoc("public", new OpenApiInfo { Title = "Studio Public API", Version = "v1" });

    c.DocInclusionPredicate((docName, apiDesc) =>
    {
        if (docName == "public")
            return apiDesc.GroupName == "public";

        return apiDesc.GroupName != "public";
    });
});

builder.Services.AddHealthChecks();
builder.Services.AddCustomRateLimiting();

var app = builder.Build();

// Apply EF Core migrations automatically on startup
//await ApplyMigrationsAsync(app);

//if (builder.Environment.IsDevelopment())
//{
//    app.Use(async (context, next) =>
//    {
//        // First middleware debug point
//        var path = context.Request.Path;
//        var method = context.Request.Method;
//
//        Debugger.Break();
//
//        await next();
//    });
//}


// Global exception handling middleware
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500; // or another appropriate status code
        context.Response.ContentType = "application/json";

        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        if (exceptionHandlerPathFeature != null)
        {
            // Log the exception (using your logging framework of choice)
            var exception = exceptionHandlerPathFeature.Error;
            // Example: logger.LogError(exception, "An unhandled exception occurred.");

            // Return a custom error response (could be more detailed if desired)
            //TODO::
            //Production:
            //await context.Response.WriteAsJsonAsync(new { error = "Sorry, something went wrong." });
            //Development:
            await context.Response.WriteAsJsonAsync(new { error = exception.Message });
        }
    });
});


//should be before
app.UseCors("TenantCORS");


var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("fa") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("fa", "fa"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    //app.UseSwaggerUI();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Studio Staff APIs");
        c.SwaggerEndpoint("/swagger/public/swagger.json", "Studio Public APIs");
    });
}

app.UseLiveness();
app.UseHealthCheck();


app.UseRouting();

// ConfigureInfrastructureMiddlewares must use after UseRouting
// because used context.GetEndpoint(); in TenantValidationMiddleware
app.ConfigureInfrastructureMiddlewares();
//must be after UseRouting
app.UseRateLimiter();
//app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<UserValidationMiddleware>();

app.MapControllers();
app.Run();

// ===== Automatic Migration Helper =====
static async Task ApplyMigrationsAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        // Optional: only run in Development/Staging environments
        // Remove or modify this condition as needed
        //if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
        //{
        var dbContext = services.GetRequiredService<StudioDbContext>();

        logger.LogInformation("Checking for pending EF Core migrations...");
        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();

        if (pendingMigrations.Any())
        {
            logger.LogInformation("Applying {Count} pending migrations: {Migrations}",
                pendingMigrations.Count(), string.Join(", ", pendingMigrations));

            await dbContext.Database.MigrateAsync();

            logger.LogInformation("Migrations applied successfully.");
        }
        else
        {
            logger.LogInformation("No pending migrations. Database is up to date.");
        }
        //}
        //else
        //{
        //    logger.LogInformation("Skipping automatic migrations in {Environment} environment.", app.Environment.EnvironmentName);
        //}
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while applying database migrations.");

        // Optional: fail fast in development, or continue in production
        // Uncomment the next line to crash the app on migration failure:
        // throw;
    }
}