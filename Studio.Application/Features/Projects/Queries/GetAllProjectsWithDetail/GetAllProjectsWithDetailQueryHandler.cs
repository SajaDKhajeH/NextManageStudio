using Studio.Application.Dtos;
using Studio.Application.Specifications;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQueryHandler(
    IStudioUnitOfWork uow, CustomerProfile.ICustomerProfileAccess profileAccess, ProjectReturns.IProjectReturnStore returns)
    : IRequestHandler<GetAllProjectsWithDetailQuery, Result<GetAllProjectsWithDetailVM>>
{
    public async Task<Result<GetAllProjectsWithDetailVM>> Handle(
        GetAllProjectsWithDetailQuery request,
        CancellationToken ct)
    {
        if (!TryNormalizeDate(request.StartDate, out var fromDate) || !TryNormalizeDate(request.EndDate, out var toDate))
            return Result<GetAllProjectsWithDetailVM>.Invalid("تاریخ فیلتر نامعتبر است؛ نمونه درست: 1405/04/15");

        var baseQuery = BuildFilteredQuery(request, fromDate, toDate);

        if (request.OnlyIndeptedFamilies)
        {
            baseQuery = baseQuery.Where(p =>
                p.Family.Transactions.Sum(t => (decimal?)(t.BedPrice - t.BesPrice)) > 0);
        }

        var count = await baseQuery.CountAsync(ct);

        // Two steps: first pick the ids of the requested page (only the sort key is computed), then load the details
        // of those rows only.
        var pageIds = await GetPageIdsAsync(baseQuery, request, ct);
        var projects = pageIds.Count == 0 ? [] : await LoadItemsAsync(pageIds, ct);
        var canViewProfile = await profileAccess.CanViewAsync(ct);
        var marks = await returns.MarksAsync(pageIds, null, ct);
        projects.ForEach(x => (x.CanViewCustomerProfile, x.Returns) = (canViewProfile, marks.GetValueOrDefault(x.Id)));

        return Result<GetAllProjectsWithDetailVM>.Ok(new GetAllProjectsWithDetailVM
        {
            Count = count,
            Projects = projects
        });
    }

    /// <summary>Converts a typed Jalali date to the stored form (Latin digits, zero padded); empty means no filter.</summary>
    private static bool TryNormalizeDate(string input, out string date)
    {
        date = null;
        if (string.IsNullOrWhiteSpace(input))
            return true;

        var parts = input.Trim().ToEnglishNumber().Split('/');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out var year) || year is < 1300 or > 1599
            || !int.TryParse(parts[1], out var month) || month is < 1 or > 12
            || !int.TryParse(parts[2], out var day) || day is < 1 or > 31)
            return false;

        date = $"{year:0000}/{month:00}/{day:00}";
        return true;
    }

    private IQueryable<Project> BuildFilteredQuery(GetAllProjectsWithDetailQuery r, string fromDate, string toDate)
    {
        // A project of a deleted family is not listed, so it must not be counted either.
        var q = uow.Projects.Where(x => x.Family != null);

        // Both bounds apply to the same time: one of the project's sessions falls inside the range.
        if (fromDate != null || toDate != null)
            q = q.Where(x => x.ProjectTimes.Any(t =>
                (fromDate == null || t.Date.CompareTo(fromDate) >= 0) &&
                (toDate == null || t.Date.CompareTo(toDate) <= 0)));

        q = r.MissingAssignment?.ToLower() switch
        {
            "photo" => q.Where(x => x.ProjectTimes.Any(t => t.PhotosActive)
                                    && !x.ProjectTimes.Any(t => t.Photos.Any(a => a.DesignerId != null))),
            "video" => q.Where(x => x.ProjectTimes.Any(t => t.VideosActive)
                                    && !x.ProjectTimes.Any(t => t.Videos.Any(a => a.EditorId != null))),
            "album" => q.Where(x => x.ProjectTimes.Any(t => t.AlbumActive)
                                    && !x.ProjectTimes.Any(t => t.Albums.Any(a => a.DesignerId != null))),
            _ => q
        };

        if (!string.IsNullOrWhiteSpace(r.FilterText))
        {
            var text = r.FilterText.Trim();
            q = q.Where(x =>
                (x.Family != null && x.Family.Title.Contains(text)) ||
                x.Code.ToString().Contains(text) ||
                x.Title.Contains(text));
        }

        if (r.ProjectTypeId.HasValue)
            q = q.Where(x => x.ProjectProjectTypes.Any(y => y.ProjectTypeId == r.ProjectTypeId.Value));

        if (r.FamilyId.HasValue)
            q = q.Where(x => x.FamilyId == r.FamilyId.Value);

        if (r.DesignerId.HasValue)
            q = q.Where(x => x.ProjectTimes.Any(pt => pt.Photos.Any(ph => ph.DesignerId == r.DesignerId)));

        if (r.DesignerStep.HasValue)
            q = q.Where(x => x.DesignerStepId == r.DesignerStep.Value);

        if (r.AlbumDesignerId.HasValue)
            q = q.Where(x => x.ProjectTimes.Any(pt => pt.Albums.Any(ph => ph.DesignerId == r.AlbumDesignerId)));

        if (r.AlbumStep.HasValue)
            q = q.Where(x => x.AlbumDesignerStepId == r.AlbumStep.Value);

        if (r.EditorId.HasValue)
            q = q.Where(x => x.ProjectTimes.Any(pt => pt.Videos.Any(ph => ph.EditorId == r.EditorId)));

        if (r.EditorStep.HasValue)
            q = q.Where(x => x.EditorStepId == r.EditorStep.Value);

        if (r.CreatorId.HasValue)
            q = q.Where(x => x.CreatedById == r.CreatorId.Value);

        if (r.StatusId.HasValue)
            q = q.Where(x => x.StatusId == r.StatusId.Value);

        if (r.OnlyForce)
            q = q.Where(x => x.IsForce);

        if (r.RulesNotAgreed)
            q = q.WhereRulesSmsSent(uow).WhereRulesNotAgreed(uow);
        else if (r.RulesSmsNotSent)
            q = q.WhereRulesSmsNotSent(uow); // APP-103: was WhereRulesSmsSent (inverted)

        return q;
    }

    /// <summary>
    /// Loads one flat query per child collection, filtered by the page's ids, and joins them in memory. A single
    /// projection with all the collections multiplied their rows together and ranked whole child tables to find the
    /// first/last time; an EF split query repeated that ranking once per collection.
    /// </summary>
    private async Task<List<GetAllProjectsWithDetailItem>> LoadItemsAsync(List<long> pageIds, CancellationToken ct)
    {
        var rows = await uow.Projects.AsNoTracking()
            .Where(p => pageIds.Contains(p.Id))
            .Select(p => new { P = p })
            .Select(x => new
            {
                x.P.TenantId,
                x.P.CreatedById,
                x.P.Id,
                x.P.Code,
                FamilyTitle = x.P.Family.Title,
                FatherMobile = x.P.Family.Father == null ? "" : x.P.Family.Father.Mobile,
                MotherMobile = x.P.Family.Mother == null ? "" : x.P.Family.Mother.Mobile,
                x.P.FamilyId,
                Urgent = x.P.IsForce,
                DebtAmount = x.P.Family.Transactions.Sum(t => (decimal?)(t.BedPrice - t.BesPrice)) ?? 0,
                x.P.CreationTime,
                x.P.StatusId,
                EditorStepTitle = x.P.EditorStep != null ? x.P.EditorStep.Title : null,
                DesignerStepTitle = x.P.DesignerStep != null ? x.P.DesignerStep.Title : null,
                SumInvoices = x.P.Invoices.Sum(i => i.SumPrice + i.TaxPrice - i.SumDiscount),
                SumPayments = x.P.Payments.Where(p => p.PayRegard != PayRegards.InvoiceDiscount).Sum(p => p.BesPrice)
            })
            .ToListAsync(ct);

        // Creators are read without the soft-delete filter (their name stays on the projects they registered), with the
        // tenant restated because IgnoreQueryFilters drops that filter too.
        var creatorIds = rows.Select(x => x.CreatedById).Distinct().ToList();
        var tenantId = rows.Count > 0 ? rows[0].TenantId : 0;
        var creators = await uow.Users.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.TenantId == tenantId && creatorIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FirstName + " " + u.LastName, ct);

        var types = (await uow.ProjectProjectTypes.AsNoTracking()
                .Where(x => pageIds.Contains(x.ProjectId))
                .OrderBy(x => x.Id)
                .Select(x => new { x.ProjectId, x.ProjectType.Id, x.ProjectType.Title })
                .ToListAsync(ct))
            .ToLookup(x => x.ProjectId, x => new ItemComboBoxDto { Id = x.Id, Title = x.Title });

        var times = await uow.ProjectTimes.AsNoTracking()
            .Where(x => pageIds.Contains(x.ProjectId))
            .Select(x => new { x.Id, x.ProjectId, x.Date, x.Time, x.LocationId, x.HallId })
            .ToListAsync(ct);
        var timesByProject = times.GroupBy(x => x.ProjectId).ToDictionary(g => g.Key, g => g.OrderBy(t => t.Id).ToList());
        var projectOfTime = times.ToDictionary(x => x.Id, x => x.ProjectId);
        var timeIds = projectOfTime.Keys.ToList();
        var lastTimeIds = timesByProject.Values.Select(x => x[^1].Id).ToList();

        var staffs = (await uow.ProjectTimes.AsNoTracking()
                .Where(t => lastTimeIds.Contains(t.Id))
                .SelectMany(t => t.Staffs.Select(s => new
                {
                    TimeId = t.Id,
                    s.Id,
                    s.StaffUserRole.UserId,
                    s.StaffUserRole.User.FirstName,
                    s.StaffUserRole.User.LastName
                }))
                .ToListAsync(ct))
            .OrderBy(x => x.Id)
            .DistinctBy(x => (x.TimeId, x.UserId)) // one name for somebody with two roles
            .ToLookup(x => x.TimeId, x => new ItemComboBoxDto { Id = x.Id, Title = $"{x.FirstName} {x.LastName}" });

        var photos = await uow.ProjectPhotos.AsNoTracking()
            .Where(x => timeIds.Contains(x.ProjectTimeId))
            .Select(x => new
            {
                x.ProjectTimeId,
                x.SelectCount,
                WorkerId = x.DesignerId,
                Name = x.Designer.FirstName + " " + x.Designer.LastName
            })
            .ToListAsync(ct);

        var videos = await uow.ProjectVideos.AsNoTracking()
            .Where(x => timeIds.Contains(x.ProjectTimeId))
            .Select(x => new
            {
                x.Id,
                x.ProjectTimeId,
                x.ClipTypeId,
                WorkerId = (long?)x.EditorId,
                Name = x.Editor.FirstName + " " + x.Editor.LastName
            })
            .ToListAsync(ct);

        var albums = await uow.ProjectAlbums.AsNoTracking()
            .Where(x => timeIds.Contains(x.ProjectTimeId))
            .Select(x => new
            {
                x.Id,
                x.ProjectTimeId,
                x.TypeId,
                WorkerId = x.DesignerId,
                Name = x.Designer.FirstName + " " + x.Designer.LastName
            })
            .ToListAsync(ct);

        var photoCounts = photos.GroupBy(x => x.ProjectTimeId).ToDictionary(g => g.Key, g => g.Sum(x => x.SelectCount ?? 0));
        var albumTypeIds = albums.GroupBy(x => x.ProjectTimeId).ToDictionary(g => g.Key, g => g.MaxBy(x => x.Id).TypeId);
        var videoTypeIds = videos.GroupBy(x => x.ProjectTimeId).ToDictionary(g => g.Key, g => g.MaxBy(x => x.Id).ClipTypeId);

        var itemIds = times.SelectMany(x => new long?[] { x.LocationId, x.HallId })
            .Concat(albumTypeIds.Values)
            .Concat(videoTypeIds.Values)
            .Where(x => x != null)
            .Select(x => x.Value)
            .Distinct()
            .ToList();
        var items = await uow.Items.AsNoTracking()
            .Where(x => itemIds.Contains(x.Id))
            .Select(x => new ItemComboBoxDto { Id = x.Id, Title = x.Title })
            .ToDictionaryAsync(x => x.Id, ct);
        ItemComboBoxDto Item(long? id) => id != null && items.TryGetValue(id.Value, out var item) ? item : null;

        var designers = NamesByProject(photos.Select(x => (x.ProjectTimeId, x.WorkerId, x.Name)), projectOfTime);
        var editors = NamesByProject(videos.Select(x => (x.ProjectTimeId, x.WorkerId, x.Name)), projectOfTime);
        var albumDesigners = NamesByProject(albums.Select(x => (x.ProjectTimeId, x.WorkerId, x.Name)), projectOfTime);

        // Finance V3: per-project balance and customer debt of the whole page in four queries (no per-row query).
        var ledgers = await Finance.Ledger.FamilyLedgerReader.LoadManyAsync(uow, rows.Select(x => x.FamilyId).ToList(), ct);

        var byId = rows.ToDictionary(x => x.Id);
        return pageIds.Where(byId.ContainsKey).Select(id =>
        {
            var x = byId[id];
            var projectTimes = timesByProject.GetValueOrDefault(id);
            var last = projectTimes?[^1];
            var projectTypes = types[id].ToList();
            return new GetAllProjectsWithDetailItem
            {
                Id = x.Id,
                Title = $"{x.FamilyTitle}({string.Join("-", projectTypes.Select(t => t.Title))})",
                Code = x.Code,
                Types = projectTypes,
                Family = x.FamilyTitle,
                FamilyId = x.FamilyId,
                FatherMobile = x.FatherMobile,
                MotherMobile = x.MotherMobile,
                Urgent = x.Urgent,
                DebtAmount = x.DebtAmount,
                CreationDateTime = x.CreationTime,
                CreationDate = x.CreationTime.ToShamsi(),
                CreationTime = x.CreationTime.TimeOfDay.ToTime(),
                Creator = creators.GetValueOrDefault(x.CreatedById, "---"),
                StatusId = x.StatusId,
                EditorStep = x.EditorStepTitle ?? "---",
                DesignerStep = x.DesignerStepTitle ?? "---",
                Designer = designers.GetValueOrDefault(id, "---"),
                Editor = editors.GetValueOrDefault(id, "---"),
                AlbumDesigner = albumDesigners.GetValueOrDefault(id, "---"),
                Date = projectTimes?[0].Date ?? "---",
                LastTime = last == null ? null : new GetAllProjectsWithDetailProjectTimeModel
                {
                    Date = last.Date,
                    Time = last.Time.ToTime(),
                    Location = Item(last.LocationId),
                    Hall = Item(last.HallId),
                    PhotoCount = photoCounts.GetValueOrDefault(last.Id),
                    AlbumType = Item(albumTypeIds.GetValueOrDefault(last.Id)),
                    VideoType = Item(videoTypeIds.GetValueOrDefault(last.Id)),
                    Staffs = staffs[last.Id].ToList()
                },
                SumPayments = x.SumPayments,
                SumInvoices = x.SumInvoices,
                ProjectBalance = ledgers.TryGetValue(x.FamilyId, out var ledger) ? ledger.ProjectBalance(x.Id) : null,
                CustomerDebt = ledger?.ProjectsDebt
            };
        }).ToList();
    }

    /// <summary>The distinct assigned workers of each project, as the comma separated text the list shows.</summary>
    private static Dictionary<long, string> NamesByProject(
        IEnumerable<(long TimeId, long? WorkerId, string Name)> assignments,
        IReadOnlyDictionary<long, long> projectOfTime)
        => assignments
            .Where(x => x.WorkerId != null)
            .GroupBy(x => projectOfTime[x.TimeId])
            .ToDictionary(
                g => g.Key,
                g => string.Join("، ", g.DistinctBy(x => x.WorkerId).OrderBy(x => x.WorkerId).Select(x => x.Name)));

    private async Task<List<long>> GetPageIdsAsync(
        IQueryable<Project> q,
        GetAllProjectsWithDetailQuery request,
        CancellationToken ct)
    {
        IQueryable<long> ids = request.SortBy?.ToLower() switch
        {
            // One grouped pass over the ledger / log instead of a sub-query per project.
            "debt" => from p in q
                      join d in uow.Transactions
                              .GroupBy(t => t.FamilyId)
                              .Select(g => new { FamilyId = (long?)g.Key, Debt = g.Sum(t => t.BedPrice - t.BesPrice) })
                          on (long?)p.FamilyId equals d.FamilyId into debts
                      from d in debts.DefaultIfEmpty()
                      orderby ((decimal?)d.Debt ?? 0) descending, p.CreationTime descending, p.Id descending
                      select p.Id,
            "lastactivity" => from p in q
                              join l in uow.ProjectLogs
                                      .GroupBy(x => x.ProjectId)
                                      .Select(g => new { ProjectId = g.Key, Last = g.Max(x => x.CreationTime) })
                                  on p.Id equals l.ProjectId into logs
                              from l in logs.DefaultIfEmpty()
                              orderby (DateTime?)l.Last descending, p.CreationTime descending, p.Id descending
                              select p.Id,
            "asc" => q.OrderBy(p => p.CreationTime).ThenBy(p => p.Id).Select(p => p.Id),
            _ => q.OrderByDescending(p => p.CreationTime).ThenByDescending(p => p.Id).Select(p => p.Id)
        };

        if (request.Skip is > 0)
            ids = ids.Skip(request.Skip.Value);
        if (request.Take is > 0)
            ids = ids.Take(request.Take.Value);

        return await ids.ToListAsync(ct);
    }
}
