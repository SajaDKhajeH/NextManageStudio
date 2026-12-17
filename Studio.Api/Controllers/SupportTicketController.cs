using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Studio.Api.Authorization;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Enums;

namespace Studio.Api.Controllers;

/// <summary>Error reports: staff file them from any page, the platform admin handles them across studios.</summary>
public class SupportTicketController : BaseController
{
    private const int MaxRequestBytes = 7 * 1024 * 1024;

    public sealed record ConfigDto(bool Enabled, int MaxFiles, int MaxFileBytes);

    // Nullable on purpose: this project has nullable on, so a plain string field would be required by model binding.
    public sealed class CreateForm
    {
        public Guid ClientRequestId { get; set; }
        public string? Description { get; set; }
        public string? Expected { get; set; }
        public SupportSeverity Severity { get; set; }
        public string? PageUrl { get; set; }
        public string? AppVersion { get; set; }
        public string? Viewport { get; set; }
        public string? ContextJson { get; set; }
        public List<IFormFile>? Files { get; set; }
    }

    [HttpGet]
    public ActionResult<Result<ConfigDto>> Config([FromServices] IOptionsMonitor<SupportTicketOptions> options)
        => Result<ConfigDto>.Ok(new ConfigDto(options.CurrentValue.Enabled, SupportTicketRules.MaxFiles, SupportTicketRules.MaxFileBytes));

    [HttpPost]
    [Consumes("multipart/form-data")]
    [EnableRateLimiting(RateLimitPolicies.SupportTicket)]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<ActionResult<Result<SupportTicketCreatedDto>>> Create([FromForm] CreateForm form, CancellationToken ct)
    {
        var files = form.Files ?? [];
        // Checked before anything is copied; the handler checks again.
        if (files.Count > SupportTicketRules.MaxFiles || files.Any(x => x.Length > SupportTicketRules.MaxFileBytes))
            return Result<SupportTicketCreatedDto>.Invalid("حداکثر ۳ تصویر، هرکدام کمتر از ۲ مگابایت");

        var images = new List<byte[]>();
        foreach (var file in files)
        {
            using var buffer = new MemoryStream();
            await file.CopyToAsync(buffer, ct);
            images.Add(buffer.ToArray());
        }

        return await Mediator.Send(new CreateSupportTicketCommand(form.ClientRequestId, form.Description!, form.Expected!,
            form.Severity, form.PageUrl!, form.AppVersion!, Request.Headers.UserAgent.ToString(), form.Viewport!,
            form.ContextJson!, images), ct);
    }

    [HttpGet]
    public async Task<ActionResult<Result<SupportThreadPage>>> Mine([FromQuery] int pageIndex, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => await Mediator.Send(new GetSupportThreadsQuery(false, pageIndex, pageSize), ct);

    [HttpGet]
    public async Task<ActionResult<Result<SupportThread>>> Get([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetSupportThreadQuery(id, false), ct);

    [HttpGet]
    public async Task<IActionResult> Attachment([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetOwnSupportAttachmentQuery(id), ct) is { } file
            ? File(file.Content, file.ContentType, $"attachment-{id}")
            : NotFound();

    [HttpGet]
    public async Task<ActionResult<Result<int>>> UnreadCount(CancellationToken ct)
        => await Mediator.Send(new GetSupportUnreadCountQuery(), ct);

    [HttpPost, EnableRateLimiting(RateLimitPolicies.SupportTicket)]
    public async Task<ActionResult<Result>> Reply([FromBody] ReplyToSupportTicketCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpPost]
    public async Task<ActionResult<Result>> MarkRead([FromBody] MarkSupportReadCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    [HttpGet, Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<SupportThreadPage>>> StaffReports([FromQuery] int pageIndex, [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => await Mediator.Send(new GetSupportThreadsQuery(true, pageIndex, pageSize), ct);

    [HttpGet, Authorize(Policy = StudioPolicies.Admin)]
    public async Task<ActionResult<Result<SupportThread>>> StaffGet([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetSupportThreadQuery(id, true), ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> ManageReply([FromBody] ReplyAsSupportCommand command, CancellationToken ct)
        => await Mediator.Send(command with { SentBy = PlatformUserName }, ct);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<SupportTicketPage>>> Manage([FromQuery] GetSupportTicketsQuery query, CancellationToken ct)
        => await Mediator.Send(query, ct);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<SupportTicketDetail>>> ManageGet([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetSupportTicketQuery(id), ct);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<IActionResult> ManageAttachment([FromQuery] long id, CancellationToken ct)
        => await Mediator.Send(new GetSupportAttachmentQuery(id), ct) is { } file
            ? File(file.Content, file.ContentType, $"attachment-{id}")
            : NotFound();

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SetStatus([FromBody] SetSupportTicketStatusCommand command, CancellationToken ct)
        => await Mediator.Send(command with { ChangedBy = PlatformUserName }, ct);

    [HttpGet, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result<SupportNotificationSettingDto>>> NotificationSetting(CancellationToken ct)
        => await Mediator.Send(new GetSupportNotificationSettingQuery(), ct);

    [HttpPut, Authorize(Policy = StudioPolicies.PlatformAdmin)]
    public async Task<ActionResult<Result>> SaveNotificationSetting([FromBody] SaveSupportNotificationSettingCommand command, CancellationToken ct)
        => await Mediator.Send(command with { ChangedBy = PlatformUserName }, ct);

    [HttpPost, Authorize(Policy = StudioPolicies.PlatformAdmin), EnableRateLimiting(RateLimitPolicies.SupportTicket)]
    public async Task<ActionResult<Result>> TestNotification([FromBody] TestSupportNotificationCommand command, CancellationToken ct)
        => await Mediator.Send(command, ct);

    // Who is asking comes from the token, never from the body.
    private string PlatformUserName
        => User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst(JwtRegisteredClaimNames.NameId)?.Value;
}
