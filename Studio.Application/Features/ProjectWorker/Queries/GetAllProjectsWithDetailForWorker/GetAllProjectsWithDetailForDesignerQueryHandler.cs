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
        GetAllProjectsWithDetailForWorkerQuery request, CancellationToken ct)
    {
        List<long> readyForDesignStatusIds;
        if (request.Category == CheckListCategories.ProjectAlbumStep)
        {
            readyForDesignStatusIds = await uow.ProjectStatuses
                    .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForAlbum)
                    .Select(x => x.Id)
                    .ToListAsync(ct);

            if (!readyForDesignStatusIds.Any())
            {
                return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Failed("هیچکدام از وضعیت های پروژه در حالت آماده برای آلبوم نیستند!");
            }
        }
        else
        {
            readyForDesignStatusIds = await uow.ProjectStatuses
                    .Where(x => x.StepKey == Domain.Enums.ProjectStatuses.ReadyForWorking)
                    .Select(x => x.Id)
                    .ToListAsync(ct);


            if (!readyForDesignStatusIds.Any())
            {
                return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Failed("هیچکدام از وضعیت های پروژه در حالت آماده برای طراحی یا تدوین نیستند!");
            }
        }

        var projectsQuery = uow.Projects
            .Where(x => readyForDesignStatusIds.Contains(x.StatusId));


        var userId = currentUserService.UserId;
        var userRoleId = currentUserService.UserRoleId;
        var isUserInStaffTeam = currentUserService.IsStaffTeam;
        if (request.Category == CheckListCategories.ProjectDesignerStep && !isUserInStaffTeam)
        {
            projectsQuery = projectsQuery
                .Where
                (p => p.ProjectTimes.Any
                    (pt => pt.PhotosActive && pt.Photos
                        .Any(ph => ph.DesignerId == null || ph.DesignerId == userId)
                    )
                );
        }
        else if (request.Category == CheckListCategories.ProjectAlbumStep && !isUserInStaffTeam)
        {
            projectsQuery = projectsQuery
                .Where
                (p => p.ProjectTimes.Any
                    (pt => pt.AlbumActive && pt.Albums
                        .Any(al => al.DesignerId == null || al.DesignerId == userId)
                    )
                );
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep && !isUserInStaffTeam)
        {
            projectsQuery = projectsQuery
                .Where
                (p => p.ProjectTimes.Any
                    (pt => pt.VideosActive && pt.Videos
                        .Any(al => al.EditorId == null || al.EditorId == userId)
                    )
                );
        }

        bool isAdmin = currentUserService.Role == Domain.Enums.Roles.Admin;

        if (!isAdmin)
        {
            var allowedProjectTypes = await uow.DataPermissions.Where
            (x =>
                x.UserRoleId == userRoleId &&
                x.Category == DataPermissionCategories.ProjectType &&
                x.CanView
            ).Select(x => x.RowId).ToListAsync(ct);

            projectsQuery = projectsQuery.Where
                (p => p.ProjectProjectTypes.Any
                    (pt => allowedProjectTypes.Contains(pt.ProjectTypeId)
                    )
                );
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
            projectsQuery = projectsQuery
                .Where
                (p => p.ProjectTimes.Any
                    (pt => pt.PhotosActive && pt.Photos
                        .Any(ph => ph.DesignerId != null && ph.DesignerId == request.DesignerId)
                    )
                );
        }

        if (request.EditorId.HasValue)
        {
            projectsQuery = projectsQuery
                .Where
                (p => p.ProjectTimes.Any
                    (pt => pt.VideosActive && pt.Videos
                        .Any(ph => ph.EditorId != null && ph.EditorId == request.EditorId)
                    )
                );
        }

        if (request.LastStepChangeDaysGone > 0)
        {
            var cutoffDate = DateTime.Now.AddDays(-request.LastStepChangeDaysGone);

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
                    x.Code.ToString().Contains(request.SearchText) ||
                    x.Title.Contains(request.SearchText)
                );
            projectsQuery = projectsQuery
                .Where(x =>
                    x.Family.Title.Contains(request.SearchText) ||
                    x.Title.Contains(request.SearchText)
                );
        }

        var firstStepRes = await StepHelper.GetFirstStepAsync(currentUserService.UserRoleId,
            isAdmin,
            request.Category.Value,
            uow,
            ct);

        if (!firstStepRes.Success)
        {
            return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Failed(firstStepRes.Message);
        }

        long firstStep = firstStepRes.Data;

        bool isDesigner = request.Category == CheckListCategories.ProjectDesignerStep;
        bool isAlbumDesigner = request.Category == CheckListCategories.ProjectAlbumStep;
        bool isEditor = request.Category == CheckListCategories.ProjectEditorStep;
        var projects = await projectsQuery
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Select(x => new GetAllProjectsWithDetailForWorkerVM
            {
                Id = x.P.Id,
                Title = $"{x.P.Family.Title}({string.Join("-", x.P.ProjectProjectTypes.Select(t => t.ProjectType.Title))})",
                Code = x.P.Code.ToString(),
                Family = x.P.Family.Title,
                Urgent = x.P.IsForce,
                //TODO:IMPORTANT! بررسی بشه ببینیم نوع تخفیف فاکتور باید اینجا اعمال بشه یا نه باید فیلتر بشه
                DebtAmount = x.P.Payments.Sum(y => y.BedPrice - y.BesPrice),
                Date = x.P.ProjectTimes.First().Date,
                //EndDateMiladi = x.P.EndDateMiladi,
                CreationDate = x.P.CreationTime.ToShamsi(),
                CreationTime = x.P.CreationTime.TimeOfDay.ToTime(),
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                StatusId =
                isDesigner
                    ? (x.P.DesignerStepId ?? firstStep)//(x.P.DesignerId == null ? 0 : firstStep))
                    :
                isEditor ? (x.P.EditorStepId ?? firstStep)//(x.P.EditorId == null ? 0 : firstStep))
                    :
                (x.P.AlbumDesignerStepId ?? firstStep)//(x.P.AlbumDesignerId == null ? 0 : firstStep))
            }).ToListAsync(ct);

        return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Ok(projects);
    }
}
