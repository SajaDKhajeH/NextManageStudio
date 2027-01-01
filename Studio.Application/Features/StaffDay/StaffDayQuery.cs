using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Tracks.Commands;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.StaffDay;

public sealed record StaffDayRoleDto(int Id, string Title);

/// <param name="Key">What was done; the page picks the icon by it.</param>
public sealed record StaffDayCountDto(string Key, string Title, int Count);

public sealed record StaffDayChangeDto(string Label, string From, string To);

/// <param name="Kind">edit, delete, cancel, done, plan or work: the look of the row.</param>
/// <param name="BySupport">The platform's support did it, signed in as this person.</param>
public sealed record StaffDayItemDto(string Time, string Kind, string Key, string Title, string Detail, string Customer, long? FamilyId, long? ProjectId, string ProjectCode,
    bool BySupport, List<StaffDayChangeDto> Changes);

/// <param name="SignIn">HH:mm of the first sign-in of the day.</param>
/// <param name="OpenSince">Jalali day of the sign-in that was still open, when there was none on the day itself.</param>
/// <param name="LastAt">HH:mm of the last thing recorded; sessions do not count.</param>
public sealed record StaffDayPersonDto(long Id, string Name, List<StaffDayRoleDto> Roles, string SignIn, string OpenSince, string LastAt,
    List<StaffDayCountDto> Counts, List<StaffDayItemDto> Items);

/// <param name="LastSignIn">Jalali day and time of the last sign-in before; null = never.</param>
public sealed record StaffDayAbsentDto(long Id, string Name, List<StaffDayRoleDto> Roles, string LastSignIn);

public sealed record StaffDayTotalsDto(int SignedIn, int Staff, int Edits, int Done, int Appointments, int Followups, int Receipts);

/// <param name="Title">The day in words.</param>
/// <param name="Roles">The roles of the studio's staff, for the filter.</param>
/// <param name="Now">HH:mm, for today only.</param>
/// <param name="Next">Null on today.</param>
/// <param name="EditsSince">First day with a recorded edit; the changes of earlier days are unknown.</param>
public sealed record StaffDayDto(string Date, string Title, string Today, string Previous, string Next, string Now, string EditsSince, StaffDayTotalsDto Totals,
    List<StaffDayRoleDto> Roles, List<StaffDayPersonDto> People, List<StaffDayAbsentDto> Absent);

/// <param name="Date">Jalali day (yyyy/MM/dd); empty = today.</param>
/// <param name="RoleId">Only the people with this role; the totals follow.</param>
public sealed record GetStaffDayQuery(string Date = null, int? RoleId = null) : IRequest<Result<StaffDayDto>>;

/// <summary>The manager's alone (owner's decision, 2027-01-01): not for a secretary, whatever their permissions.</summary>
public sealed class GetStaffDayQueryHandler(IStaffDayReader reader, IStudioUnitOfWork uow, ICurrentUserService currentUser, ICurrentTenantService tenant)
    : IRequestHandler<GetStaffDayQuery, Result<StaffDayDto>>
{
    public async Task<Result<StaffDayDto>> Handle(GetStaffDayQuery request, CancellationToken ct)
    {
        if (currentUser.Role != Domain.Enums.Roles.Admin)
            return Result<StaffDayDto>.Forbidden("کار پرسنل را فقط مدیر می‌بیند");

        var now = AlertTime.ToTehran(DateTime.UtcNow);
        var day = now.Date;
        if (!string.IsNullOrWhiteSpace(request.Date))
        {
            if (!TrackDetailValidationRules.IsValidShamsiDate(request.Date))
                return Result<StaffDayDto>.Invalid("تاریخ معتبر نیست");
            day = new PersianDate(request.Date).MiladiDate!.Value.Date;
            if (day > now.Date)
                return Result<StaffDayDto>.Invalid("این روز هنوز نرسیده است");
        }

        var scope = new StaffDayScope(day);
        var facts = await reader.ReadAsync(scope, ct);
        var currency = CustomerBalanceRules.CurrencyLabel(await CustomerBalanceReader.IsTomanAsync(uow, tenant.CurrentTenant.TenantId, ct));
        return Result<StaffDayDto>.Ok(StaffDayBuilder.Build(facts, scope, now, currency, request.RoleId));
    }
}
