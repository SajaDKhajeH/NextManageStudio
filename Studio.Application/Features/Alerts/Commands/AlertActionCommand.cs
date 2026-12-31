using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Commands;

/// <summary>POST /Alert/Action. Read, accept and snooze are personal acts: none of them resolves the alert or stops escalation. Only accepting the alert of a flow closes it: nothing else ever would.</summary>
public sealed class AlertActionCommand : IRequest<Result>
{
    public long AlertId { get; set; }
    /// <summary><c>read</c>, <c>accept</c> or <c>snooze</c>.</summary>
    public string Action { get; set; }
    public int? SnoozeHours { get; set; }
}

public sealed class AlertActionCommandHandler(IStudioUnitOfWork uow, IAlertStore store, IAlertAccess access, ICurrentUserService currentUser)
    : IRequestHandler<AlertActionCommand, Result>
{
    public const int MaxSnoozeHours = 168;

    public async Task<Result> Handle(AlertActionCommand request, CancellationToken ct)
    {
        var viewer = await access.GetViewerAsync(ct);
        if (viewer is null)
            return Result.Forbidden("شما اجازه استفاده از مرکز هشدار را ندارید");

        var action = (request.Action ?? string.Empty).Trim().ToLowerInvariant();
        if (action is not ("read" or "accept" or "snooze"))
            return Result.Invalid("عملیات نامعتبر است");
        if (action == "snooze" && request.SnoozeHours is null or < 1 or > MaxSnoozeHours)
            return Result.Invalid("مدت تعویق باید بین ۱ تا ۱۶۸ ساعت باشد");

        var alert = await store.GetVisibleAlertAsync(request.AlertId, viewer, ct);
        if (alert is null)
            return Result.NotFound("هشدار یافت نشد");
        if (alert.Status != AlertStatus.Active)
            return Result.Conflict("این هشدار دیگر فعال نیست");

        var now = DateTime.UtcNow;
        var state = await store.GetOrAddUserStateAsync(alert.Id, viewer.UserId, ct);
        var eventType = AlertEventType.Read;
        switch (action)
        {
            case "read":
                if (state.ReadAtUtc is not null)
                    return Result.Ok();
                state.ReadAtUtc = now;
                break;
            case "accept":
                if (alert.AcceptedById is not null && alert.AcceptedById != viewer.UserId)
                    return Result.Conflict($"این هشدار قبلاً توسط {alert.AcceptedByName} پذیرفته شده است");
                if (alert.AcceptedById == viewer.UserId)
                    return Result.Ok();
                alert.AcceptedById = viewer.UserId;
                alert.AcceptedByName = await currentUser.GetFullNameAsync(ct);
                alert.AcceptedAtUtc = now;
                alert.UpdatedAtUtc = now;
                state.ReadAtUtc ??= now;
                eventType = AlertEventType.Accepted;
                if (FlowAlerts.Is(alert))
                    FlowAlerts.Close(alert, AlertStatus.Resolved, now);
                break;
            default:
                state.SnoozeUntilUtc = now.AddHours(request.SnoozeHours!.Value);
                state.ReadAtUtc ??= now;
                eventType = AlertEventType.Snoozed;
                break;
        }

        store.AddEvent(new AlertEvent { AlertId = alert.Id, RuleId = alert.RuleId, AtUtc = now, Type = eventType, ActorUserId = viewer.UserId });
        var save = await uow.SaveChangesAsync(ct); // Alert.RowVersion: a concurrent accept becomes a Conflict result
        return save.Success ? Result.Ok() : save;
    }
}
