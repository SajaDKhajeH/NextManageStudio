using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Studio.Application.Common;
using Studio.Infrastructure.Persistence.Context;
using System.Text;

namespace Studio.Api;

public static class ConfigureServices
{
    public static IServiceCollection RegisterApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Add services to the container.
        services.AddCors(options =>
        {
            options.AddPolicy("haha",
                builder =>
                {
                    //TODO::
                    string[] ok =
                    {
                        "http://localhost:60582",
                        "http://front.studiomanagement.ir"
                    };
                    builder.WithOrigins(ok)
                           .AllowAnyHeader()
                           .AllowAnyMethod()
                           .AllowCredentials(); // در صورتی که با کوکی کار می‌کنید
                });
        });

        services.AddHttpContextAccessor();

        var jwtSettings = configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["Secret"];

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
.AddJwtBearer(options =>
{
    //options.Events = new JwtBearerEvents
    //{
    //    OnAuthenticationFailed = context =>
    //    {
    //        Console.WriteLine($"Authentication failed: {context.Exception.Message}");
    //        return Task.CompletedTask;
    //    },
    //    OnTokenValidated = context =>
    //    {
    //        Console.WriteLine($"Token validated: {context.SecurityToken}");
    //        return Task.CompletedTask;
    //    }
    //};
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
    };
});
        services.AddAuthorization(options =>
        {
            options.AddPolicy("Admin", policy =>
                policy.RequireRole("Admin")); 
        });

        services.AddSingleton<Helpers.JwtTokenHelper>();

        return services;
    }
}