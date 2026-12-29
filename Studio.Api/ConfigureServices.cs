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
        AddPlatformAccounts(services);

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
        services.AddOptions<Studio.Application.Features.Authentication.PasswordChangeOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.PasswordChangeOptions.SectionName)
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.AuthSessionOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.AuthSessionOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(o => o.IdleMinutes > o.AccessTokenMinutes,
                "Authentication:Sessions:IdleMinutes must be greater than AccessTokenMinutes.")
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.CustomerSessionOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.CustomerSessionOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.TwoFactorOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.TwoFactorOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate<IOptions<Studio.Application.Features.Authentication.AuthSessionOptions>>(
                (o, sessions) => !o.Enabled || sessions.Value.Enabled,
                "Authentication:TwoFactor:Enabled needs Authentication:Sessions:Enabled.")
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.ImpersonationOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.ImpersonationOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate<IOptions<Studio.Application.Features.Authentication.AuthSessionOptions>>(
                (o, sessions) => !o.Enabled || sessions.Value.Enabled,
                "Authentication:Impersonation:Enabled needs Authentication:Sessions:Enabled.")
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.LoginThrottleOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.LoginThrottleOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(o => o.BlockAfter > o.CaptchaAfter,
                "Authentication:LoginThrottle:BlockAfter must be greater than CaptchaAfter.")
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.AccountUiOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.AccountUiOptions.SectionName)
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.DemoOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.DemoOptions.SectionName)
            .ValidateOnStart();
        return services;
    }

    /// <summary>The people who run the platform; see <c>PlatformOptions</c>.</summary>
    private static void AddPlatformAccounts(IServiceCollection services)
    {
        services.AddOptions<Studio.Application.Features.Authentication.SecurityAuditOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.SecurityAuditOptions.SectionName)
            .ValidateOnStart();
        services.AddOptions<Studio.Application.Features.Authentication.PlatformOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.PlatformOptions.SectionName);
    }

    private static void AddResultHttpMapping(IServiceCollection services)
    {
        services.AddOptions<ApiResponseOptions>().BindConfiguration(ApiResponseOptions.SectionName);
        services.Configure<MvcOptions>(options => options.Filters.Add<ResultHttpStatusFilter>());
        services.Configure<MvcOptions>(options => options.Filters.Add<LimitedAccessFilter>());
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

        // Survey token key: explicit Survey:TokenKey when configured, else derived from the JWT signing key (always present),
        // so no extra server configuration is needed to turn the feature on.
        services.AddOptions<Studio.Application.Features.Surveys.Runtime.SurveyOptions>()
            .Configure<IOptions<JwtOptions>>((survey, jwt) =>
            {
                if (string.IsNullOrWhiteSpace(survey.TokenKey))
                    survey.TokenKey = "survey:" + jwt.Value.Secret;
            });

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
        services.AddScoped<Studio.Application.Common.Interfaces.ISiteSessionContext, Studio.Api.Filter.SiteSessionContext>();
        services.AddSingleton<Studio.Application.Common.Interfaces.ISiteSessionTokens, Studio.Api.Helpers.SiteSessionTokens>();
        services.AddSingleton<Studio.Application.Common.Interfaces.ITokenIssuer>(sp => sp.GetRequiredService<JwtTokenHelper>()); // API-01
    }
}
