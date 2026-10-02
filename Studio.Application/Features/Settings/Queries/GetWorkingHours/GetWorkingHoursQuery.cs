using Studio.Application.Common.Interfaces;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Settings.Queries.GetWorkingHours;

public class WorkingHoursDto
{
    public string StartTime { get; set; }
    public string EndTime { get; set; }
    public int SlotIntervalMinutes { get; set; }
}

public record GetWorkingHoursQuery : IRequest<WorkingHoursDto>;

public class GetWorkingHoursQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService
) : IRequestHandler<GetWorkingHoursQuery, WorkingHoursDto>
{
    public async Task<WorkingHoursDto> Handle(GetWorkingHoursQuery request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;

        var settings = await uow.Settings
            .Where(x => x.TenantId == tenantId &&
                (x.Key == SettingKeys.WorkStartTime ||
                 x.Key == SettingKeys.WorkEndTime ||
                 x.Key == SettingKeys.SlotIntervalMinutes))
            .ToDictionaryAsync(x => x.Key, x => x.Value, ct);

        settings.TryGetValue(SettingKeys.WorkStartTime, out var start);
        settings.TryGetValue(SettingKeys.WorkEndTime, out var end);
        settings.TryGetValue(SettingKeys.SlotIntervalMinutes, out var interval);

        return new WorkingHoursDto
        {
            StartTime = string.IsNullOrWhiteSpace(start) ? "08:00" : start,
            EndTime = string.IsNullOrWhiteSpace(end) ? "22:00" : end,
            SlotIntervalMinutes = int.TryParse(interval, out var m) && m > 0 ? m : 60
        };
    }
}
