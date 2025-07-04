using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Studio.Application.Common;
using Studio.Domain.Entities;
using Studio.Shared.Tenancy;
using System.Data;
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
                async builder =>
                {
                    using var scope = services.BuildServiceProvider().CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<IDbConnection>();
                    var sql = "SELECT DomainName FROM base.Tenant WHERE Active=1";
                    var origins = (await db.QueryAsync<string>(sql)).ToArray();
                    var o = new List<string>();
                    o.AddRange(origins);
                    o.Add("http://localhost:60582");//"http://front.studiomanagement.ir"
                    builder.WithOrigins(o.ToArray())
                           .AllowAnyHeader()
                           .AllowAnyMethod()
                           .AllowCredentials(); //if working with cookie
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