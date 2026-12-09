using Studio.Domain.Enums;

namespace Studio.Application.Features.Schedules;

public static class ScheduleBookingMethod
{
    public const string InvalidMessage = "طریقه نوبت‌گیری انتخاب‌شده معتبر یا فعال نیست";

    /// <summary>A method newly set on a schedule must be an active booking-method item of this tenant.</summary>
    public static Task<bool> IsSelectableAsync(IStudioUnitOfWork uow, long id, CancellationToken ct)
        => uow.Items.AnyAsync(x => x.Id == id && x.Active && x.CategoryId == (short)Categories.BookingMethod, ct);
}
