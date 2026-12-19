using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Studio.Api.Filter;
using Studio.Api.Helpers;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Site;

public class SiteSessionFilterTests
{
    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = id };
    }

    private static readonly SiteSessionTokens Tokens = new(
        Options.Create(new JwtOptions { Secret = "0123456789-0123456789-0123456789-ab", Issuer = "i", Audience = "a" }), TimeProvider.System);

    private static async Task<(ActionExecutingContext Context, bool Ran)> Run(int requestTenant, string header)
    {
        var services = new ServiceCollection()
            .AddSingleton<ICurrentTenantService>(new Tenant(requestTenant))
            .AddSingleton<ISiteSessionTokens>(Tokens)
            .BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = services };
        if (header != null)
            http.Request.Headers[SiteSessionAttribute.HeaderName] = header;
        var context = new ActionExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()), [], new Dictionary<string, object>(), new object());

        var ran = false;
        await new SiteSessionAttribute().OnActionExecutionAsync(context, () =>
        {
            ran = true;
            return Task.FromResult<ActionExecutedContext>(null);
        });
        return (context, ran);
    }

    [Fact]
    public async Task A_token_of_this_studio_passes_and_gives_the_mobile()
    {
        var (context, ran) = await Run(7, Tokens.Issue(7, "09121234567").Token);

        Assert.True(ran);
        Assert.Null(context.Result);
        Assert.Equal("09121234567", new SiteSessionContext(new HttpContextAccessor { HttpContext = context.HttpContext }).Mobile);
    }

    [Fact]
    public async Task A_token_of_another_studio_missing_or_forged_is_refused_the_same_way()
    {
        foreach (var header in new[] { Tokens.Issue(8, "09121234567").Token, null, "", "forged.token" })
        {
            var (context, ran) = await Run(7, header);
            Assert.False(ran);
            Assert.Equal(401, ((ObjectResult)context.Result).StatusCode);
        }
    }
}
