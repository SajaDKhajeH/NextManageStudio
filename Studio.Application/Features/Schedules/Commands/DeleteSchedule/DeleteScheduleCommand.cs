namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

/// <param name="DeleteDeposit">How to treat a deposit recorded for the schedule: <c>true</c> deletes it with the schedule,
/// <c>false</c> keeps it in the family's ledger, <c>null</c> = not decided yet (the handler then answers
/// <c>IsConfirmationNeeded</c> instead of deleting when a deposit exists).</param>
public record DeleteScheduleCommand(long Id, bool? IsConfirmedSendNotif, bool? DeleteDeposit = null) : IRequest<Result<DeleteCommandDto>>;
