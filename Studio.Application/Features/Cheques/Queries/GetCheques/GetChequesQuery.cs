using Studio.Domain.Enums;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Cheques.Queries.GetCheques;

/// <summary>ManageCheque.aspx list. <see cref="PageIndex"/> is 1-based (the page's paging).</summary>
public class GetChequesQuery : IRequest<Result<PaginatedResultDto<ChequeDto>>>
{
    public string Search { get; set; }
    public long? FamilyId { get; set; }
    public string DueFrom { get; set; }
    public string DueTo { get; set; }
    /// <summary>Pending | Cleared | Bounced | Returned | Overdue (Pending past due).</summary>
    public string Status { get; set; }
    public decimal? AmountMin { get; set; }
    public decimal? AmountMax { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class GetChequesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetChequesQuery, Result<PaginatedResultDto<ChequeDto>>>
{
    public const int MaxPageSize = 200;

    public async Task<Result<PaginatedResultDto<ChequeDto>>> Handle(GetChequesQuery request, CancellationToken ct)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var today = ChequeRules.Today();

        var query = uow.Cheques.AsNoTracking();

        if (request.FamilyId.HasValue)
            query = query.Where(x => x.FamilyId == request.FamilyId);

        if (!string.IsNullOrWhiteSpace(request.DueFrom))
        {
            var from = ChequeRules.NormalizeDate(request.DueFrom);
            if (from == null)
                return Result<PaginatedResultDto<ChequeDto>>.Invalid("تاریخ شروع سررسید معتبر نیست");
            query = query.Where(x => string.Compare(x.DueDate, from) >= 0);
        }
        if (!string.IsNullOrWhiteSpace(request.DueTo))
        {
            var to = ChequeRules.NormalizeDate(request.DueTo);
            if (to == null)
                return Result<PaginatedResultDto<ChequeDto>>.Invalid("تاریخ پایان سررسید معتبر نیست");
            query = query.Where(x => string.Compare(x.DueDate, to) <= 0);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (request.Status == "Overdue")
                query = query.Where(x => x.Status == ChequeStatuses.Pending && string.Compare(x.DueDate, today) < 0);
            else if (ChequeRules.TryParseStatus(request.Status, out var status))
                query = query.Where(x => x.Status == status);
            else
                return Result<PaginatedResultDto<ChequeDto>>.Invalid("وضعیت چک معتبر نیست");
        }

        if (request.AmountMin.HasValue)
            query = query.Where(x => x.Amount >= request.AmountMin);
        if (request.AmountMax.HasValue)
            query = query.Where(x => x.Amount <= request.AmountMax);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().Replace('ي', 'ی').Replace('ك', 'ک');
            query = query.Where(x =>
                x.Family.Title.Contains(s) ||
                x.OwnerName.Contains(s) ||
                x.CheckNumber.Contains(s) ||
                x.BankName.Contains(s) ||
                (x.Project != null && x.Project.Code.Contains(s)));
        }

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderBy(x => x.DueDate).ThenBy(x => x.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.FamilyId,
                FamilyTitle = x.Family.Title,
                x.Amount,
                x.OwnerName,
                x.CheckNumber,
                x.BankName,
                x.BranchName,
                x.DueDate,
                x.Status,
                x.CreationTime,
                CreatedBy = x.CreatedBy.FirstName + " " + x.CreatedBy.LastName,
                x.ProjectId,
                ProjectCode = x.Project == null ? null : x.Project.Code,
                x.InvoiceId,
                x.Description,
                x.ClearedDate,
                x.Version
            })
            .ToListAsync(ct);

        var items = rows.Select(x => new ChequeDto
        {
            Id = x.Id,
            FamilyId = x.FamilyId,
            FamilyTitle = x.FamilyTitle,
            Amount = x.Amount,
            OwnerName = x.OwnerName,
            CheckNumber = x.CheckNumber,
            BankName = x.BankName,
            BranchName = x.BranchName,
            DueDate = x.DueDate,
            Status = ChequeRules.StatusName(x.Status),
            AllowedStatuses = Domain.Entities.Cheques.Cheque.AllowedNext(x.Status).Select(ChequeRules.StatusName).ToList(),
            CanEdit = x.Status is ChequeStatuses.Pending or ChequeStatuses.Bounced,
            CanDelete = x.Status != ChequeStatuses.Cleared,
            CreatedAt = x.CreationTime.ToShamsi() + " - " + x.CreationTime.ToString("HH:mm"),
            CreatedBy = x.CreatedBy?.Trim(),
            ProjectId = x.ProjectId,
            ProjectCode = x.ProjectCode,
            InvoiceId = x.InvoiceId,
            Description = x.Description,
            ClearedDate = x.ClearedDate,
            Version = x.Version
        }).ToList();

        return Result<PaginatedResultDto<ChequeDto>>.Ok(new PaginatedResultDto<ChequeDto>
        {
            Items = items,
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = total
        });
    }
}
