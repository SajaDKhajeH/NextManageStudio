using Keys = Studio.Domain.NotifyHelper.Constants.Keys;
using Studio.Shared.Tenancy;

namespace Studio.Application.Features.Schedules.Notifications;

/// <summary>The customer-panel link a studio may put in its appointment messages (never there by default).</summary>
public static class CustomerPanelLink
{
    /// <summary>Appended to the keyword list of the messages that support it.</summary>
    public const string Keyword = "-" + Keys.CustomerPanel;

    /// <summary>Short address of the panel on the studio's own domain (<c>panel.aspx</c> of the frontend).</summary>
    private const string Path = "/panel";

    /// <summary>
    /// The link for <paramref name="template"/>; empty when the text has no such keyword or the studio has no usable
    /// domain. Reads the studio's row by id because messages are delivered in the background, without a request.
    /// </summary>
    public static async Task<string> ForAsync(IStudioUnitOfWork uow, int tenantId, string template, CancellationToken ct)
    {
        if (template?.Contains(Keys.CustomerPanel, StringComparison.Ordinal) != true)
            return "";
        var domain = await uow.Tenants.AsNoTracking().Where(x => x.Id == tenantId).Select(x => x.DomainName).FirstOrDefaultAsync(ct);
        var origin = TenantOrigin.Normalize(domain, "https");
        return origin == null ? "" : origin + Path;
    }
}
