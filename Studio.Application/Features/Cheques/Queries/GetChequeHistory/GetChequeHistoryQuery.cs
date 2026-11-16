using Studio.Shared.Extentions;

namespace Studio.Application.Features.Cheques.Queries.GetChequeHistory;

/// <summary>Audit trail of one cheque, newest first (includes deleted cheques, so a deletion stays explainable).</summary>
public record GetChequeHistoryQuery(long ChequeId) : IRequest<Result<ChequeHistoryDto>>;

public class GetChequeHistoryQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetChequeHistoryQuery, Result<ChequeHistoryDto>>
{
    public async Task<Result<ChequeHistoryDto>> Handle(GetChequeHistoryQuery request, CancellationToken ct)
    {
        // ChequeHistory has its own tenant filter; the cheque itself may be soft-deleted.
        var rows = await uow.ChequeHistories
            .AsNoTracking()
            .Where(x => x.ChequeId == request.ChequeId)
            .OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Action,
                ActorName = x.CreatedBy.FirstName + " " + x.CreatedBy.LastName,
                x.CreationTime,
                x.Note,
                x.ChangesJson
            })
            .ToListAsync(ct);

        if (rows.Count == 0)
            return Result<ChequeHistoryDto>.NotFound(ChequeRules.NotFoundMessage);

        return Result<ChequeHistoryDto>.Ok(new ChequeHistoryDto
        {
            Items = rows.Select(x => new ChequeHistoryItemDto
            {
                Action = x.Action.ToString(),
                ActorName = x.ActorName?.Trim(),
                CreatedAt = x.CreationTime.ToShamsi() + " - " + x.CreationTime.ToString("HH:mm"),
                Note = x.Note,
                Changes = ChequeRules.ReadChanges(x.ChangesJson)
            }).ToList()
        });
    }
}
