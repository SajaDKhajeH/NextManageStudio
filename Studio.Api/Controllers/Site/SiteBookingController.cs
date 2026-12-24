using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Studio.Api.Extensions;
using Studio.Api.Filter;
using Studio.Application.Common;
using Studio.Application.Features.Site.Public;

namespace Studio.Api.Controllers.Site;

/// <summary>Booking with a proven mobile (header <c>X-Site-Session</c>): keeping a time, then submitting.</summary>
[SiteSession]
[EnableRateLimiting(RateLimitPolicies.SiteSubmit)]
public class SiteBookingController : SiteBaseController
{
    public sealed record HoldBody(long TopicId, long HallId, string Date, string Start);

    /// <summary>Keeps the chosen time for the mobile of the session; answers with the payment options for the next step.</summary>
    [HttpPost("holds")]
    public async Task<ActionResult<Result<SiteHoldDto>>> Hold([FromBody] HoldBody body, CancellationToken ct)
        => await Mediator.Send(new CreateSiteHoldCommand(body.TopicId, body.HallId, body.Date, body.Start), ct);

    [HttpDelete("holds/{code}")]
    public async Task<ActionResult<Result>> ReleaseHold(string code, CancellationToken ct)
        => await Mediator.Send(new ReleaseSiteHoldCommand(code), ct);

    /// <remarks>
    /// Both are nullable on purpose: MVC treats a non-nullable one as required and refuses the request itself, with no message for
    /// the customer. What is required depends on the payment method and is decided by the handler.
    /// </remarks>
    public sealed class SubmitForm
    {
        /// <summary>The form as JSON (see <c>SiteSubmitData</c>).</summary>
        public string? Data { get; set; }
        /// <summary>The receipt, for the receipt payment method.</summary>
        public IFormFile? Receipt { get; set; }
    }

    /// <summary>Final step: multipart with the JSON in <c>data</c> and the receipt, if any, in <c>receipt</c>.</summary>
    [HttpPost("requests")]
    [RequestSizeLimit(SiteReceiptRules.MaxBytes + 256 * 1024)]
    public async Task<ActionResult<Result<SiteSubmitResultDto>>> Submit([FromForm] SubmitForm form, CancellationToken ct)
    {
        byte[] receipt = null;
        if (form.Receipt is { Length: > 0 } file)
        {
            // Never read more than the limit plus one byte: the rules then refuse an oversized file.
            await using var stream = file.OpenReadStream();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(new LimitedWriter(buffer, SiteReceiptRules.MaxBytes + 1), ct);
            receipt = buffer.ToArray();
        }
        return await Mediator.Send(new SubmitSiteRequestCommand(form.Data, receipt), ct);
    }

    private sealed class LimitedWriter(Stream inner, int limit) : Stream
    {
        private int _written;
        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            var take = Math.Min(buffer.Length, limit - _written);
            if (take > 0)
                inner.Write(buffer[..take]);
            _written += Math.Max(take, 0);
        }
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) { Write(buffer.AsSpan(offset, count)); return Task.CompletedTask; }
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default) { Write(buffer.Span); return ValueTask.CompletedTask; }
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
