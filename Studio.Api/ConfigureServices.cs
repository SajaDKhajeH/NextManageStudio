using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Studio.Application.Common.Interfaces;
using System.Data;
using System.Text;

namespace Studio.Api;

public static class ConfigureServices
{
    public static IServiceCollection RegisterApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        SetCORSOrigins(services);

        services.AddHttpContextAccessor();

        AddAuthorization(services, configuration);

        return services;
    }

    private static void SetCORSOrigins(IServiceCollection services)
    {
        using var scope = services.BuildServiceProvider().CreateScope();
        var connectionFactory = scope.ServiceProvider.GetRequiredService<ISqlConnectionFactory>();
        var sql = "SELECT DomainName FROM base.Tenant WHERE Active=1";
        var db = connectionFactory.CreateOpenConnectionAsync(default).GetAwaiter().GetResult();
        var origins = db.Query<string>(sql).ToArray();//never be async
        var l = origins.ToList();
#if DEBUG
        l.Add("localhost:57706");
#endif
        var listValidOrigins = GetValidOrigins(l.ToArray());

        sql = "SELECT WebsiteUrl FROM base.Tenant WHERE Active=1";
        origins = db.Query<string>(sql).ToArray();//never be async
        listValidOrigins.AddRange(GetValidOrigins(l.ToArray()));

        listValidOrigins = listValidOrigins.Distinct().ToList();


        services.AddCors(options =>
        {
            options.AddPolicy("TenantCORS",
                //never be async
                builder =>
                {

                    builder.WithOrigins(listValidOrigins.ToArray())
                           .AllowAnyHeader()
                           .AllowAnyMethod()
                           .AllowCredentials(); //if working with cookie
                });
        });


    }

    private static List<string> GetValidOrigins(string[] origins)
    {
        origins = origins.Select(NormalizeDomain).ToArray();
        var o = new List<string>();

        o.AddRange(origins.Select(x => $"http://{x}").ToArray());
        o.AddRange(origins.Select(x => $"https://{x}").ToArray());

        o.AddRange(origins.Select(x => $"http://www.{x}").ToArray());
        o.AddRange(origins.Select(x => $"https://www.{x}").ToArray());

        return o;
    }

    private static string NormalizeDomain(string url)
    {
        try
        {
            if (url.Contains("localhost"))
                return url;

            var uri = new Uri(url);
            return uri.Host;
        }
        catch
        {
            return url;
        }
    }

    private static void AddAuthorization(IServiceCollection services, IConfiguration configuration)
    {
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
    }
}