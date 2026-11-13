namespace Studio.Application.Features.Transactions;

/// <summary>
/// One lock per booking deposit (INFRA-06): taken by the payment callback before it credits a schedule deposit and by
/// the SMS worker before it auto-cancels an unpaid booking, so "is the deposit paid?" and "cancel the booking" cannot
/// interleave with a payment being credited.
/// </summary>
public static class ScheduleDepositLock
{
    public static string For(int tenantId, long scheduleId) => $"schedule-deposit:{tenantId}:{scheduleId}";
}
