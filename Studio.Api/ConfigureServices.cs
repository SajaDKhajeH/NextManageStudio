using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Studio.Api.Authorization;
using Studio.Api.Cors;
using Studio.Api.ExceptionHandling;
using Studio.Api.Filter;
using Studio.Api.Helpers;
using Studio.Api.Options;
using System.Text;

namespace Studio.Api;

public static class ConfigureServices
{
    /// <summary>
    /// Presentation-layer registrations. Performs no I/O and never builds a service provider;
    /// anything that needs data (CORS origins) or validated settings (JWT) is resolved lazily at runtime.
    /// </summary>
    public static IServiceCollection RegisterApiServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);

        services.AddOptions<SecurityOptions>().BindConfiguration(SecurityOptions.SectionName);
        services.AddOtpDelivery();

        services.AddApiErrorHandling();
        AddResultHttpMapping(services);
        AddTenantCors(services);
        AddJwtAuthentication(services);
        AddReleaseNotes(services);

        return services;
    }

    /// <summary>
    /// SEC-D04: returning OTPs in API responses is a local-testing switch; startup fails if it is enabled outside the
    /// Development environment.
    /// </summary>
    public static IServiceCollection AddOtpDelivery(this IServiceCollection services)
    {
        services.AddOptions<Studio.Application.Features.Authentication.OtpDeliveryOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.OtpDeliveryOptions.SectionName)
            .Validate<IHostEnvironment>(
                (o, env) => !o.ReturnCodeInResponse || env.IsDevelopment(),
                "Authentication:Otp:ReturnCodeInResponse may only be enabled in the Development environment.")
            .ValidateOnStart();
        return services;
    }

    private static void AddReleaseNotes(IServiceCollection services)
    {
        services.AddOptions<ReleaseNotesOptions>()
            .BindConfiguration(ReleaseNotesOptions.SectionName)
            .Validate(o => o.CiKey.Length == 0 || o.CiKey.Length >= ReleaseNotesOptions.MinCiKeyLength,
                $"{ReleaseNotesOptions.SectionName}:{nameof(ReleaseNotesOptions.CiKey)} must be at least {ReleaseNotesOptions.MinCiKeyLength} characters.")
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.PlatformOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.PlatformOptions.SectionName);
    }

    private static void AddResultHttpMapping(IServiceCollection services)
    {
        services.AddOptions<ApiResponseOptions>().BindConfiguration(ApiResponseOptions.SectionName);
        services.Configure<MvcOptions>(options => options.Filters.Add<ResultHttpStatusFilter>());
    }

    private static void AddTenantCors(IServiceCollection services)
    {
        services.AddOptions<TenantCorsOptions>()
            .BindConfiguration(TenantCorsOptions.SectionName)
            .Validate(o => o.AdditionalOrigins.All(x => Uri.TryCreate(x, UriKind.Absolute, out _)),
                $"{TenantCorsOptions.SectionName}:{nameof(TenantCorsOptions.AdditionalOrigins)} must contain absolute origins (e.g. http://localhost:57706).")
            .ValidateOnStart();

        services.AddCors();
        services.Replace(ServiceDescriptor.Singleton<ICorsPolicyProvider, TenantCorsPolicyProvider>());
    }

    private static void AddJwtAuthentication(IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                var settings = jwt.Value;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = true,
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        // SEC-01: staff-only by default (fallback + default policy); public and customer endpoints opt out explicitly.
        services.AddAuthorization(StudioPolicies.Configure);

        services.AddSingleton<JwtTokenHelper>();
        services.AddSingleton<Studio.Application.Common.Interfaces.ITokenIssuer>(sp => sp.GetRequiredService<JwtTokenHelper>()); // API-01
    }
}
