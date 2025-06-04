using Microsoft.AspNetCore.Localization;
using Serilog;
using Studio.Api;
using System.Globalization;
using Studio.Infrastructure.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
{
    builder.Services.RegisterApplicationServices()
                    .RegisterInfrastructureServices()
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

var app = builder.Build();

app.UseCors("haha");
app.ConfigureInfrastructureMiddlewares();

var supportedCultures = new[] { new CultureInfo("en"), new CultureInfo("fa") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("fa","fa"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});


// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
