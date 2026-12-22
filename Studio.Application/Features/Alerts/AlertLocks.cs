namespace Studio.Application.Features.Alerts;

/// <summary>
/// ONE application lock per tenant for everything that changes alert configuration or alert state: saving a rule, saving the
/// settings and the evaluation run all take it, then re-read what they depend on. Without it a worker that read "enabled"
/// could insert alerts right after the admin switched the module off and cancelled them.
/// </summary>
public static class AlertLocks
{
    public static string For(int tenantId) => $"alert-rules:{tenantId}";
}
