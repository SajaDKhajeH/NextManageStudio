using Studio.Application.Mappers;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

public class GetAllSchedulesOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSchedulesOfProjectQuery, List<SchedulesOfProjectViewModel>>
{
    public async Task<List<SchedulesOfProjectViewModel>> Handle(GetAllSchedulesOfProjectQuery request, CancellationToken ct)
    {
        var schedulesQuery = uow.Schedules.AsQueryable();
        if (request.ProjectId.HasValue)
        {
            schedulesQuery = schedulesQuery.Where(x => x.ProjectId != null && x.ProjectId == request.ProjectId);
        }
        else
        {
            schedulesQuery = schedulesQuery.Where(x => x.Id == request.ScheduleId);
        }
        var data = await schedulesQuery
            .Select(x => new SchedulesOfProjectViewModel
            {
                Id = x.Id,
                FamilyId = x.FamilyId,
                Date = x.Date,
                Time = x.Time,
                CancelDesc = x.CancelDesc,
                CancelCauseId = x.CancelCauseId,
                IsCancel = x.IsCanceled,
                CreationDateTime = x.CreationTime.ToShamsiWithTime(),
                Creator = $"{x.CreatedBy.FirstName} {x.CreatedBy.LastName}",
                DepositAmount = x.Transactions.Sum(y => y.BesPrice),
                Desc = x.Description,
                PhototTopic = x.PhotoTopic.ToCombo(),
                Duration = x.Duration.ToString(),
                Hall = x.Hall.ToCombo(),
                Location = x.Location.ToCombo(),
                ReservationPersonnelId = x.ReservationPersonnelId
            }).ToListAsync(ct);
        await AddReservationAsync(data, ct);
        return data;
    }

    private async Task AddReservationAsync(List<SchedulesOfProjectViewModel> data, CancellationToken ct)
    {
        var known = data.Where(x => x.ReservationPersonnelId != null).ToList();
        if (known.Count == 0)
            return;
        var names = await Features.Execution.ExecutionPeople.NamesAsync(uow, known.Select(x => x.ReservationPersonnelId.Value), ct);
        var role = await uow.ExecutionRoles.AsNoTracking().FirstOrDefaultAsync(
            x => x.SystemKey == Domain.Entities.Execution.ExecutionRole.ReservationKey && x.Active, ct);
        var enabled = role != null && await Features.Execution.ExecutionCapabilities.IsEnabledAsync(uow, role.TenantId, ct);
        foreach (var item in known)
        {
            item.ReservationPersonnelTitle = names.GetValueOrDefault(item.ReservationPersonnelId.Value);
            if (enabled)
                item.ExecutionAssignmentSuggestions =
                [
                    new Features.Execution.ExecutionAssignmentDto
                    {
                        RoleId = role.Id,
                        RoleTitle = role.Title,
                        PersonnelId = item.ReservationPersonnelId.Value,
                        PersonnelTitle = item.ReservationPersonnelTitle ?? ""
                    }
                ];
        }
    }
}
