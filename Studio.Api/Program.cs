using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;
using Serilog;
using Studio.Api;
using Studio.Api.Extentions;
using Studio.Api.Middlewares;
using Studio.Infrastructure.Middlewares;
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

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle


// Configure Serilog for file logging
var appDirectory = AppContext.BaseDirectory; // Application base directory
var logPath = Path.Combine(appDirectory, "logs");
Log.Logger = new LoggerConfiguration()
    .WriteTo.File($@"{logPath}\app-log-.txt", rollingInterval: RollingInterval.Day) // Writes logs to a file
    .CreateLogger();

builder.Host.UseSerilog();
builder.Services.AddSingleton<Serilog.ILogger>(Log.Logger);


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();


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

app.ConfigureInfrastructureMiddlewares();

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
    app.UseSwaggerUI();
}

app.UseLiveness();
app.UseHealthCheck();

app.UseRouting();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<UserValidationMiddleware>();

app.MapControllers();
app.Run();
