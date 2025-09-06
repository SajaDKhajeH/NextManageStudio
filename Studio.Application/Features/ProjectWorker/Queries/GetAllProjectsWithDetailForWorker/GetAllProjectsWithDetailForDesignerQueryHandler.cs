using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) : IRequestHandler<GetAllProjectsWithDetailForWorkerQuery, Result<List<GetAllProjectsWithDetailForWorkerVM>>>
{
    public async Task<Result<List<GetAllProjectsWithDetailForWorkerVM>>> Handle(GetAllProjectsWithDetailForWorkerQuery request, CancellationToken cancellationToken)
    {
        var readyForDesignStatusIds = await uow.ProjectStatuses
            .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        var projectsQuery = uow.Projects
            .Where(x => readyForDesignStatusIds.Contains(x.StatusId));

        projectsQuery = projectsQuery.Where(x => x.DesignerId == null || x.DesignerId == currentUserService.UserId);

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

        var categoryId = (short)(request.Category == CheckListCategories.ProjectDesignerStep ? Categories.DesignerSteps : Categories.EditorSteps);
        var setps = await uow.Items
                .Where(x => x.Active && x.CategoryId == categoryId)
                .OrderBy(x => x.Priority)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

        if (!setps.Any())
        {
            string objectTitle = request.Category == CheckListCategories.ProjectDesignerStep ? "عکس" : "فیلم";
            return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Failed($"ابتدا مراحل آماده سازی {objectTitle} را از اطلاعات پایه ثبت کنید");
        }

        long firstStep = 0;
        foreach (var step in setps)
        {
            var permissionCategory = request.Category == CheckListCategories.ProjectDesignerStep ? DataPermissionCategories.DesignerSteps : DataPermissionCategories.EditorSteps;
            if (uow.DataPermissions.Any(x => x.RowId == step && x.Category == permissionCategory && x.UserRoleId == currentUserService.UserRoleId && x.CanView))
            {
                firstStep = step;
                break;
            }
        }
        if (firstStep == 0)
        {
            if (isAdmin)
            {
                firstStep = setps.First();
            }
            if (firstStep == 0)
            {
                return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Failed("شما به هیچ مرحله ای دسترسی ندارید!");
            }
        }
        bool isDesigner = request.Category == CheckListCategories.ProjectDesignerStep;
        var projects = await projectsQuery
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new GetAllProjectsWithDetailForWorkerVM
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
                StatusId = isDesigner ? (x.P.DesignerStepId ?? (x.P.DesignerId == null ? 0 : firstStep)) : (x.P.EditorStepId ?? (x.P.EditorId == null ? 0 : firstStep))
            }).ToListAsync(cancellationToken);

        return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Ok(projects);
    }
}
