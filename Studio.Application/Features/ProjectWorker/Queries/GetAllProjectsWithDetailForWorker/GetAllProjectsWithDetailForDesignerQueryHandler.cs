using Studio.Application.Common.Interfaces;
using Studio.Application.Features.ProjectWorker;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService)
    : IRequestHandler<GetAllProjectsWithDetailForWorkerQuery, Result<List<GetAllProjectsWithDetailForWorkerVM>>>
{
    public async Task<Result<List<GetAllProjectsWithDetailForWorkerVM>>> Handle(
        GetAllProjectsWithDetailForWorkerQuery request, CancellationToken cancellationToken)
    {
        var readyForDesignStatusIds = await uow.ProjectStatuses
            .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        var projectsQuery = uow.Projects
            .Where(x => readyForDesignStatusIds.Contains(x.StatusId));


        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            projectsQuery =
                projectsQuery.Where(x => x.ProjectFiles.Any(y => y.ProjectFileType == ProjectFileTypes.Picture));
            if (!currentUserService.IsStaffTeam)
            {
                projectsQuery =
                    projectsQuery.Where(x => x.DesignerId == null || x.DesignerId == currentUserService.UserId);
            }
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            projectsQuery =
                projectsQuery.Where(x => x.ProjectFiles.Any(y => y.ProjectFileType == ProjectFileTypes.Video));
            if (!currentUserService.IsStaffTeam)
            {
                projectsQuery = projectsQuery.Where(x => x.EditorId == null || x.EditorId == currentUserService.UserId);
            }
        }

        bool isAdmin = currentUserService.Role == Domain.Enums.Roles.Admin;

        if (!isAdmin)
        {
            var allowedProjectTypes = await uow.DataPermissions.Where
            (x =>
                x.UserRoleId == currentUserService.UserRoleId &&
                x.Category == DataPermissionCategories.ProjectType &&
                x.CanView
            ).Select(x => x.RowId).ToListAsync(cancellationToken);

            projectsQuery = projectsQuery.Where(x => allowedProjectTypes.Contains(x.ProjectTypeId));
        }

        if (request.FamilyId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.FamilyId == request.FamilyId);
        }

        if (request.CreatorId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.CreatedById == request.CreatorId.Value);
        }

        if (request.DesignerId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.DesignerId == request.DesignerId);
        }

        if (request.EditorId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.EditorId == request.EditorId);
        }

        if (request.LastStepChangeDaysGone > 0)
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-request.LastStepChangeDaysGone);

            projectsQuery = projectsQuery
                .Where(x => x.LastStepChangeTime != null &&
                            x.LastStepChangeTime <= cutoffDate);
        }

        if (request.OnlyForce ?? false)
        {
            projectsQuery = projectsQuery.Where(x => x.IsForce);
        }

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            projectsQuery = projectsQuery
                .Where(x =>
                    x.Family.Title.Contains(request.SearchText) ||
                    x.Title.Contains(request.SearchText) ||
                    x.StartDate.Contains(request.SearchText)
                );
        }

        var firstStepRes = await StepHelper.GetFirstStepAsync(currentUserService.UserRoleId,
            isAdmin,
            request.Category.Value,
            uow,
            cancellationToken);

        if (!firstStepRes.Success)
        {
            return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Failed(firstStepRes.Message);
        }

        long firstStep = firstStepRes.Data;

        bool isDesigner = request.Category == CheckListCategories.ProjectDesignerStep;
        var projects = await projectsQuery
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new GetAllProjectsWithDetailForWorkerVM
            {
                Id = x.P.Id,
                Title = x.P.Title,
                Family = x.P.Family.Title,
                Urgent = x.P.IsForce,
                DebtAmount = x.P.Payments.Sum(y => y.BedPrice - y.BesPrice),
                Date = x.P.StartDate,
                EndDateMiladi = x.P.EndDateMiladi,
                CreationDate = x.P.CreationTime.ToShamsi(),
                CreationTime = x.P.CreationTime.TimeOfDay.ToTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                StatusId = isDesigner
                    ? (x.P.DesignerStepId ?? (x.P.DesignerId == null ? 0 : firstStep))
                    : (x.P.EditorStepId ?? (x.P.EditorId == null ? 0 : firstStep))
            }).ToListAsync(cancellationToken);

        return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Ok(projects);
    }
}