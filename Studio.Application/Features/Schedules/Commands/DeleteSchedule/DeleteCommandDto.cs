namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

/// <param name="IsConfirmationNeeded">True when nothing was deleted because the schedule has a deposit and the caller
/// has not yet said whether to delete or keep it (<c>DeleteDeposit</c> is null).</param>
/// <param name="DepositAmount">Total deposit recorded for the schedule (only meaningful when confirmation is needed).</param>
public record DeleteCommandDto(bool IsConfirmationNeeded, decimal DepositAmount = 0);
