using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Application.Features.Execution;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerProjectTimes;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IProjectReturnStore returns,
    CustomerProfile.ICustomerProfileAccess profileAccess)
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

        // What waits for a correction stays on the board in any status: the project may go on to the album while a photo is corrected.
        var corrections = await returns.OpenCorrectionProjectsAsync(ProjectWorkKinds.Of(request.Category).Value, ct);
        var correctionIds = corrections.ToList();
        // A project of a deleted family is not listed, so it must not be counted either.
        var projectsQuery = uow.Projects
            .Where(x => (readyForDesignStatusIds.Contains(x.StatusId) || (correctionIds.Contains(x.Id) && !x.IsFailed)) && x.Family != null);
        // A board lists a project only when one of its times has that work switched on (owner's decision). An open correction
        // stays listed, else it could not be closed any more.
        projectsQuery = request.Category switch
        {
            CheckListCategories.ProjectDesignerStep => projectsQuery.Where(x => x.ProjectTimes.Any(t => t.PhotosActive) || correctionIds.Contains(x.Id)),
            CheckListCategories.ProjectAlbumStep => projectsQuery.Where(x => x.ProjectTimes.Any(t => t.AlbumActive) || correctionIds.Contains(x.Id)),
            _ => projectsQuery.Where(x => x.ProjectTimes.Any(t => t.VideosActive) || correctionIds.Contains(x.Id))
        };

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

        if (request.ProjectTypeId.HasValue)
        {
            projectsQuery = projectsQuery.Where(x => x.ProjectProjectTypes.Any(pt => pt.ProjectTypeId == request.ProjectTypeId.Value));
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
                    x.Code.Contains(request.SearchText) ||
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
        var category = request.Category.Value;
        var today = ExecutionRules.Day(DateTime.UtcNow);
        var byDeadline = string.Equals(request.SortBy, "nearDeadline", StringComparison.OrdinalIgnoreCase);
        // What stands in the last step is finished whether or not its times were marked one by one.
        var lastStep = await LastStepAsync(category, ct);

        Dictionary<long, string> deliveries = [];
        if (byDeadline || request.OnlyOverdue == true)
            deliveries = (await ProjectWorks.All(uow, category).VisibleTo(currentUserService)
                    .Where(x => x.DoneAtUtc == null && x.DeliveryDate != null && x.DeliveryDate != "" && projectsQuery.Any(p => p.Id == x.ProjectId))
                    .ToListAsync(ct))
                .GroupBy(x => x.ProjectId).ToDictionary(x => x.Key, ProjectWorks.NextDelivery);

        // Two steps, like the project board: first pick the ids to show from a narrow row per project, then load the
        // details of those rows only.
        var steps = await projectsQuery.AsNoTracking()
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.CreationTime,
                p.DesignerStepId,
                p.EditorStepId,
                p.AlbumDesignerStepId
            })
            .ToListAsync(ct);

        var rows = steps.Select(x => new StepRow(
            x.Id,
            x.Code,
            x.CreationTime,
            (request.Category switch
            {
                CheckListCategories.ProjectDesignerStep => x.DesignerStepId,
                CheckListCategories.ProjectEditorStep => x.EditorStepId,
                _ => x.AlbumDesignerStepId
            }) ?? firstStep,
            deliveries.GetValueOrDefault(x.Id),
            corrections.Contains(x.Id)));
        if (request.OnlyOverdue == true)
            rows = rows.Where(x => x.StepId != lastStep && IsPast(x.Delivery, today));

        var page = SelectPage(rows, request);
        var projects = page.Count == 0 ? [] : await LoadItemsAsync(page, category, lastStep, today, ct);

        return Result<List<GetAllProjectsWithDetailForWorkerVM>>.Ok(projects);
    }

    private sealed record StepRow(long Id, string Code, DateTime CreationTime, long StepId, string Delivery, bool Correction);

    private static bool IsPast(string day, string today) => day != null && string.CompareOrdinal(day, today) < 0;

    private async Task<long> LastStepAsync(CheckListCategories category, CancellationToken ct)
    {
        var categoryId = (short)(category switch
        {
            CheckListCategories.ProjectDesignerStep => Categories.DesignerSteps,
            CheckListCategories.ProjectEditorStep => Categories.EditorSteps,
            _ => Categories.AlbumSteps
        });
        var steps = await uow.Items.Where(x => x.Active && x.CategoryId == categoryId)
            .OrderByDescending(x => x.Priority).Select(x => x.Id).Take(2).ToListAsync(ct);
        return steps.Count > 1 ? steps[0] : 0; // a board of one step has no end
    }

    private static List<(StepRow Row, int StepTotal)> SelectPage(
        IEnumerable<StepRow> rows,
        GetAllProjectsWithDetailForWorkerQuery request)
    {
        if (request.StepId.HasValue)
            rows = rows.Where(x => x.StepId == request.StepId.Value);

        var take = request.TakePerStep is > 0 ? request.TakePerStep.Value : int.MaxValue;

        return rows.GroupBy(x => x.StepId)
            .SelectMany(step =>
            {
                var total = step.Count();
                // A correction comes before everything else, whatever the chosen order.
                var first = step.OrderByDescending(x => x.Correction);
                var ordered = request.SortBy?.ToLowerInvariant() switch
                {
                    "oldest" => first.ThenBy(x => x.CreationTime).ThenBy(x => x.Id),
                    "code" => first.ThenBy(x => x.Code, CodeComparer).ThenByDescending(x => x.CreationTime),
                    "neardeadline" => first.ThenBy(x => x.Delivery ?? "9999", StringComparer.Ordinal).ThenByDescending(x => x.CreationTime).ThenByDescending(x => x.Id),
                    _ => first.ThenByDescending(x => x.CreationTime).ThenByDescending(x => x.Id)
                };
                return ordered.Take(take).Select(x => (x, total));
            })
            .ToList();
    }

    /// <summary>Codes made of digits compare as numbers (2 before 10), the way the board sorts them.</summary>
    private static readonly Comparer<string> CodeComparer = Comparer<string>.Create((a, b) =>
        long.TryParse(a, out var x) && long.TryParse(b, out var y)
            ? x.CompareTo(y)
            : string.CompareOrdinal(a ?? "", b ?? ""));

    private async Task<List<GetAllProjectsWithDetailForWorkerVM>> LoadItemsAsync(
        List<(StepRow Row, int StepTotal)> page,
        CheckListCategories category,
        long lastStep,
        string today,
        CancellationToken ct)
    {
        var ids = page.Select(x => x.Row.Id).ToList();

        var details = await uow.Projects.AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.TenantId, p.CreatedById, p.IsForce, p.FamilyId, FamilyTitle = p.Family.Title })
            .ToDictionaryAsync(x => x.Id, ct);

        // Creators are read without the soft-delete filter (their name stays on the projects they registered), with the
        // tenant restated because IgnoreQueryFilters drops that filter too.
        var creatorIds = details.Values.Select(x => x.CreatedById).Distinct().ToList();
        var tenantId = details.Values.Select(x => x.TenantId).FirstOrDefault();
        var creators = await uow.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.TenantId == tenantId && creatorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FirstName + " " + u.LastName, ct);

        var types = (await uow.ProjectProjectTypes.AsNoTracking()
                .Where(x => ids.Contains(x.ProjectId))
                .OrderBy(x => x.Id)
                .Select(x => new { x.ProjectId, x.ProjectTypeId, x.ProjectType.Title })
                .ToListAsync(ct))
            .ToLookup(x => x.ProjectId, x => new ItemComboBoxDto { Id = x.ProjectTypeId, Title = x.Title });

        //TODO:IMPORTANT! بررسی بشه ببینیم نوع تخفیف فاکتور باید اینجا اعمال بشه یا نه باید فیلتر بشه
        var debts = await uow.Transactions.AsNoTracking()
            .Where(x => x.ProjectId != null && ids.Contains(x.ProjectId.Value))
            .GroupBy(x => x.ProjectId.Value)
            .Select(g => new { ProjectId = g.Key, Debt = g.Sum(x => x.BedPrice - x.BesPrice) })
            .ToDictionaryAsync(x => x.ProjectId, x => x.Debt, ct);

        var firstDates = (await uow.ProjectTimes.AsNoTracking()
                .Where(x => ids.Contains(x.ProjectId))
                .Select(x => new { x.Id, x.ProjectId, x.Date })
                .ToListAsync(ct))
            .GroupBy(x => x.ProjectId)
            .ToDictionary(g => g.Key, g => g.MinBy(x => x.Id).Date);

        var works = (await ProjectWorks.All(uow, category).VisibleTo(currentUserService)
                .Where(x => ids.Contains(x.ProjectId)).ToListAsync(ct))
            .ToLookup(x => x.ProjectId);
        var marks = await returns.MarksAsync(ids, ProjectWorkKinds.Of(category).Value, ct);
        var timesOf = await WorkerTimesReader.ReadAsync(uow, currentUserService, category, ids, ct);

        var canViewProfile = await profileAccess.CanViewAsync(ct);

        return page.Where(x => details.ContainsKey(x.Row.Id)).Select(entry =>
        {
            var row = entry.Row;
            var x = details[row.Id];
            var mine = works[row.Id].ToList();
            var times = mine.GroupBy(w => w.TimeId).ToList();
            var delivery = ProjectWorks.NextDelivery(mine);
            return new GetAllProjectsWithDetailForWorkerVM
            {
                Id = row.Id,
                Title = $"{x.FamilyTitle}({string.Join("-", types[row.Id].Select(t => t.Title))})",
                Types = types[row.Id].ToList(),
                Code = row.Code,
                Family = x.FamilyTitle,
                FamilyId = canViewProfile ? x.FamilyId : null,
                CanViewCustomerProfile = canViewProfile,
                Urgent = x.IsForce,
                DebtAmount = debts.GetValueOrDefault(row.Id),
                Date = firstDates.GetValueOrDefault(row.Id),
                CreationDate = row.CreationTime.ToShamsi(),
                CreationTime = row.CreationTime.TimeOfDay.ToTime(),
                Creator = creators.GetValueOrDefault(x.CreatedById, "---"),
                StatusId = row.StepId,
                StepTotal = entry.StepTotal,
                TimeCount = times.Count,
                DoneTimeCount = times.Count(t => t.All(w => w.DoneAtUtc != null)),
                DeliveryDate = delivery,
                Overdue = row.StepId != lastStep && IsPast(delivery, today),
                SelectedPhotoCount = mine.Any(w => w.SelectCount != null) ? mine.Sum(w => w.SelectCount ?? 0) : null,
                Returns = marks.GetValueOrDefault(row.Id),
                Times = timesOf[row.Id].Times,
                OtherTimes = timesOf[row.Id].OtherTimes
            };
        }).ToList();
    }
}
