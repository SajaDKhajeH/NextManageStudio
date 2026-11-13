using Studio.Application.Dtos;
using Studio.Application.Mappers;
using Studio.Application.Specifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetAllProjectsWithDetailQuery, Result<GetAllProjectsWithDetailVM>>
{
    public async Task<Result<GetAllProjectsWithDetailVM>> Handle(
        GetAllProjectsWithDetailQuery request,
        CancellationToken ct)
    {
        var baseQuery = BuildFilteredQuery(request);

        if (request.OnlyIndeptedFamilies)
        {
            baseQuery = baseQuery.Where(p =>
                p.Family.Transactions.Sum(t => (decimal?)(t.BedPrice - t.BesPrice)) > 0);
        }

        var count = await baseQuery.CountAsync(ct);

        var dbQuery = BuildDbProjection(baseQuery);
        dbQuery = ApplySort(dbQuery, request.SortBy);
        if (request.Take is > 0)
            dbQuery = dbQuery.Take(request.Take.Value);

        var rawList = await dbQuery.AsNoTracking().ToListAsync(ct);

        var projects = rawList.Select(x => new GetAllProjectsWithDetailItem
        {
            Id = x.Id,
            Title = $"{x.FamilyTitle}({string.Join("-", x.Types.Select(t => t.Title))})",
            Code = x.Code,
            Types = x.Types.Select(t => t.ToCombo()).ToList(),
            Family = x.FamilyTitle,
            FamilyId = x.FamilyId,
            FatherMobile = x.FatherMobile,
            MotherMobile = x.MotherMobile,
            Urgent = x.Urgent,
            DebtAmount = x.DebtAmount,
            CreationDateTime = x.CreationDateTime,
            CreationDate = x.CreationDateTime.ToShamsi(),
            CreationTime = x.CreationDateTime.TimeOfDay.ToTime(),
            Creator = x.Creator,
            StatusId = x.StatusId,
            EditorStep = x.EditorStepTitle ?? "---",
            DesignerStep = x.DesignerStepTitle ?? "---",
            Designer = x.DesignerNames != null && x.DesignerNames.Any()
                ? string.Join("، ", x.DesignerNames)
                : "---",
            Editor = x.EditorNames != null && x.EditorNames.Any()
                ? string.Join("، ", x.EditorNames)
                : "---",
            AlbumDesigner = x.AlbumDesignerNames != null && x.AlbumDesignerNames.Any()
                ? string.Join("، ", x.AlbumDesignerNames)
                : "---",
            Date = x.FirstDate?.Date ?? "---",
            LastTime = x.LastTime == null ? null : new GetAllProjectsWithDetailProjectTimeModel
            {
                Date = x.LastTime.Date,
                Time = x.LastTime.Time.ToTime(),
                Location = x.LastTime.Location.ToCombo(),
                Hall = x.LastTime.Hall.ToCombo(),
                PhotoCount = x.LastTime.PhotoCount,
                AlbumType = x.LastTime.AlbumType.ToCombo(),
                VideoType = x.LastTime.VideoType.ToCombo(),
                Staffs = x.LastTime.Staffs.Select(s => s.ToCombo()).ToList()
            },
            SumPayments = x.SumPayments,
            SumInvoices = x.SumInvoices,

        }).ToList();

        return Result<GetAllProjectsWithDetailVM>.Ok(new GetAllProjectsWithDetailVM
        {
            Count = count,
            Projects = projects
        });
    }

    private IQueryable<Project> BuildFilteredQuery(GetAllProjectsWithDetailQuery r)
    {
        var q = uow.Projects.AsQueryable();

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

    private record DbProjectDto
    {
        public long Id { get; init; }
        public string Title { get; init; }
        public string FatherMobile { get; init; }
        public string MotherMobile { get; init; }
        public string Code { get; init; }
        public string FamilyTitle { get; init; }
        public long FamilyId { get; init; }
        public bool Urgent { get; init; }
        public decimal DebtAmount { get; init; }
        public DateTime CreationDateTime { get; init; }
        public string Creator { get; init; }
        public long StatusId { get; init; }
        public string EditorStepTitle { get; init; }
        public string DesignerStepTitle { get; init; }
        public string AlbumDesignerStepTitle { get; init; }
        public List<Item> Types { get; init; }
        public DbProjectTimeDto FirstDate { get; init; }
        public DbProjectTimeDto LastTime { get; init; }
        public decimal SumPayments { get; set; }
        public decimal SumInvoices { get; set; }
        // Designer names from ProjectTimes.Photos
        public List<string> DesignerNames { get; init; }
        // Editor names from ProjectTimes.Videos
        public List<string> EditorNames { get; init; }
        // AlbumDesigner names from ProjectTimes.Albums
        public List<string> AlbumDesignerNames { get; init; }
    }

    private record DbProjectTimeDto
    {
        public string Date { get; init; }
        public TimeSpan? Time { get; init; }
        public Item Location { get; init; }
        public Item Hall { get; init; }
        public int PhotoCount { get; init; }
        public Item AlbumType { get; init; }
        public Item VideoType { get; init; }
        public List<DbProjectTimeStaffDto> Staffs { get; init; }
    }

    private record DbProjectTimeStaffDto
    {
        public long Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public decimal Fee { get; set; }
        public ItemComboBoxDto ToCombo()
        {
            return new ItemComboBoxDto
            {
                Id = Id,
                Title = $"{FirstName} {LastName}"
            };
        }
    }

    private IQueryable<DbProjectDto> BuildDbProjection(IQueryable<Project> q)
    {
        return q
            .Join(uow.Users,
                p => p.CreatedById,
                u => u.Id,
                (p, u) => new { P = p, U = u })
            .Select(x => new DbProjectDto
            {
                Id = x.P.Id,
                Title = x.P.Title,
                Code = x.P.Code,
                FamilyTitle = x.P.Family.Title,
                FatherMobile = x.P.Family.Father == null ? "" : x.P.Family.Father.Mobile,
                MotherMobile = x.P.Family.Mother == null ? "" : x.P.Family.Mother.Mobile,
                FamilyId = x.P.FamilyId,
                Urgent = x.P.IsForce,
                DebtAmount = x.P.Family.Transactions.Sum(t => (decimal?)(t.BedPrice - t.BesPrice)) ?? 0,
                CreationDateTime = x.P.CreationTime,
                Creator = x.U.FirstName + " " + x.U.LastName,
                StatusId = x.P.StatusId,
                EditorStepTitle = x.P.EditorStep != null ? x.P.EditorStep.Title : null,
                DesignerStepTitle = x.P.DesignerStep != null ? x.P.DesignerStep.Title : null,
                AlbumDesignerStepTitle = x.P.AlbumDesignerStep != null ? x.P.AlbumDesignerStep.Title : null,
                Types = x.P.ProjectProjectTypes.Select(y => y.ProjectType).ToList(),
                FirstDate = x.P.ProjectTimes
                    .OrderBy(pt => pt.Id)
                    .Select(pt => new DbProjectTimeDto
                    {
                        Date = pt.Date,
                        Time = pt.Time
                    })
                    .FirstOrDefault(),
                LastTime = x.P.ProjectTimes
                    .OrderByDescending(pt => pt.Id)
                    .Select(pt => new DbProjectTimeDto
                    {
                        Date = pt.Date,
                        Time = pt.Time,
                        Location = pt.Location,
                        Hall = pt.Hall,
                        PhotoCount = pt.Photos.Sum(ph => (int?)ph.SelectCount) ?? 0,
                        AlbumType = pt.Albums.OrderByDescending(v => v.Id).Select(v => v.Type).FirstOrDefault(),
                        VideoType = pt.Videos.OrderByDescending(v => v.Id).Select(v => v.ClipItem).FirstOrDefault(),
                        Staffs = pt.Staffs.Select(y => new DbProjectTimeStaffDto
                        {
                            Id = y.Id,
                            FirstName = y.StaffUserRole.User.FirstName,
                            LastName = y.StaffUserRole.User.LastName,
                        }).ToList()
                    })
                    .FirstOrDefault(),
                SumInvoices = x.P.Invoices.Sum(i => i.SumPrice + i.TaxPrice - i.SumDiscount),
                SumPayments = x.P.Payments.Where(p => p.PayRegard != Domain.Enums.PayRegards.InvoiceDiscount).Sum(p => p.BesPrice),
                // Extract Designer names from all ProjectTimes.Photos - use GroupBy to avoid EF Core Distinct limitation
                DesignerNames = x.P.ProjectTimes
                    .SelectMany(pt => pt.Photos)
                    .Where(ph => ph.DesignerId != null)
                    .Select(ph => new { ph.DesignerId, Name = ph.Designer.FirstName + " " + ph.Designer.LastName })
                    .GroupBy(x => x.DesignerId)
                    .Select(g => g.First().Name)
                    .ToList(),
                // Extract Editor names from all ProjectTimes.Videos
                EditorNames = x.P.ProjectTimes
                    .SelectMany(pt => pt.Videos)
                    .Where(v => v.EditorId != null)
                    .Select(v => new { v.EditorId, Name = v.Editor.FirstName + " " + v.Editor.LastName })
                    .GroupBy(x => x.EditorId)
                    .Select(g => g.First().Name)
                    .ToList(),
                // Extract AlbumDesigner names from all ProjectTimes.Albums
                AlbumDesignerNames = x.P.ProjectTimes
                    .SelectMany(pt => pt.Albums)
                    .Where(a => a.DesignerId != null)
                    .Select(a => new { a.DesignerId, Name = a.Designer.FirstName + " " + a.Designer.LastName })
                    .GroupBy(x => x.DesignerId)
                    .Select(g => g.First().Name)
                    .ToList()
            });
    }

    private IQueryable<DbProjectDto> ApplySort(
        IQueryable<DbProjectDto> q,
        string sortBy)
    {
        return sortBy?.ToLower() switch
        {
            "debt" => q.OrderByDescending(x => x.DebtAmount),
            "asc" => q.OrderBy(x => x.CreationDateTime),
            "des" => q.OrderByDescending(x => x.CreationDateTime),
            "lastactivity" => q.OrderByDescending(x =>
                                  uow.ProjectLogs
                                     .Where(l => l.ProjectId == x.Id)
                                     .Max(l => (DateTime?)l.CreationTime)),
            _ => q.OrderByDescending(x => x.CreationDateTime)
        };
    }
}
