namespace Studio.Application.Features.Families.Services;

/// <summary>Outcome of one recipient of <see cref="ISendNotificationService.SendAllAsync"/> (APP-400).</summary>
public sealed class PersonSendResult : Result
{
    public long PersonId { get; init; }

    /// <summary>The payment link generated for this recipient (payment messages only).</summary>
    public string Url { get; set; }
}
