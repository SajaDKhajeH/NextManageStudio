using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) : IRequestHandler<GetAllProjectsWithDetailForWorkerQuery, Result<List<GetAllProjectsWithDetailForWorkerViewModel>>>
{
    public async Task<Result<List<GetAllProjectsWithDetailForWorkerViewModel>>> Handle(GetAllProjectsWithDetailForWorkerQuery request, CancellationToken cancellationToken)
    {
        var readyForDesignStatusIds = await uow.ProjectStatuses
            .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        var projectsQuery = uow.Projects
            .Where(x => readyForDesignStatusIds.Contains(x.StatusId));

        projectsQuery = projectsQuery.Where(x => x.DesginerId == null || x.DesginerId == currentUserService.UserId);

        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectFiles.Any(x => x.ProjectFileType == ProjectFileTypes.Picture));
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectFiles.Any(x => x.ProjectFileType == ProjectFileTypes.Video));
        }

        bool isAdmin = (Domain.Enums.Roles)(await uow.UserRoles
            .Where(x => x.Id == currentUserService.UserRoleId)
            .Select(x => x.RoleId)
            .SingleAsync(cancellationToken)) == Domain.Enums.Roles.Admin;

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
        if (!string.IsNullOrEmpty(request.StartDate))
        {
            //projectsQuery = projectsQuery.Where(x => x.StartDate > request.StartDate);
        }
        if (!string.IsNullOrEmpty(request.EndDate))
        {
            //projectsQuery = projectsQuery.Where(x => x.EndDate > request.EndDate);
        }
        if (request.FamilyId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.FamilyId == request.FamilyId);
        }
        if (request.ProjectTypeId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectTypeId == request.ProjectTypeId);
        }
        //if (request.DesignerId.HasValue)
        //{
        //    projectsQuery = projectsQuery.Where(x => x.DesginerId == request.DesignerId);
        //}
        if (request.PhotographerId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectFiles.Any(y => y.WorkerId == request.PhotographerId && y.ProjectFileType == ProjectFileTypes.Picture));
        }
        if (request.EditorId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.EditorId == request.EditorId);
        }
        if (request.VideographerId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectFiles.Any(y => y.WorkerId == request.VideographerId && y.ProjectFileType == ProjectFileTypes.Video));
        }
        var categoryId = (short)(request.Category == CheckListCategories.ProjectDesignerStep ? Categories.DesignerSteps : Categories.EditorSteps);
        var setps = await uow.Items
                .Where(x => x.Active && x.CategoryId == categoryId)
                .OrderBy(x => x.Priority)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

        if (!setps.Any())
        {
            string objectTitle = request.Category == CheckListCategories.ProjectDesignerStep ? "عکس" : "فیلم";
            return Result<List<GetAllProjectsWithDetailForWorkerViewModel>>.Failed($"ابتدا مراحل آماده سازی {objectTitle} را از اطلاعات پایه ثبت کنید");
        }

        Guid firstStep = Guid.Empty;
        foreach (var step in setps)
        {
            var permissionCategory = request.Category == CheckListCategories.ProjectDesignerStep ? DataPermissionCategories.DesignerSteps : DataPermissionCategories.EditorSteps;
            if (uow.DataPermissions.Any(x => x.RowId == step && x.Category == permissionCategory && x.UserRoleId == currentUserService.UserRoleId && x.CanView))
            {
                firstStep = step;
                break;
            }
        }
        if (firstStep == Guid.Empty)
        {
            if (isAdmin)
            {
                firstStep = setps.First();
            }
            if (firstStep == Guid.Empty)
            {
                return Result<List<GetAllProjectsWithDetailForWorkerViewModel>>.Failed("شما به هیچ مرحله ای دسترسی ندارید!");
            }
        }
        bool isDesigner = request.Category == CheckListCategories.ProjectDesignerStep;
        var projects = await projectsQuery
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new GetAllProjectsWithDetailForWorkerViewModel
            {
                Id = x.P.Id,
                Title = x.P.Title,
                Family = x.P.Family.Title,
                Urgent = x.P.IsForce,
                DebtAmount = x.P.Invoices.Sum(x => x.SumPrice - x.SumDiscount),
                Date = x.P.StartDate,
                EndDateMiladi = x.P.EndDateMiladi,
                CreationDate = x.P.CreationTime.ToShamsi(),
                CreationTime = x.P.CreationTime.TimeOfDay.ToTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                StatusId = isDesigner ? (x.P.DesignerStepId ?? (x.P.DesginerId == null ? Guid.Empty : firstStep)) : (x.P.EditorStepId ?? (x.P.EditorId == null ? Guid.Empty : firstStep))
            }).ToListAsync(cancellationToken);

        return Result<List<GetAllProjectsWithDetailForWorkerViewModel>>.Ok(projects);
    }
}
