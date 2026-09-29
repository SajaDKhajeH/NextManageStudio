using Studio.Application.Common.Interfaces;
using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Queries.GetPayments;

public class GetPaymentsQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService currentTenantService)
    : IRequestHandler<GetPaymentsQuery, PaginatedResultDto<PayDto>>
{
    public async Task<PaginatedResultDto<PayDto>> Handle(GetPaymentsQuery request, CancellationToken ct)
    {
        Domain.Enums.PayRegards[] paymentRegards =
        [
            Domain.Enums.PayRegards.CustomerPay,
            Domain.Enums.PayRegards.ScheduleDeposit
        ];
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        var paymentsQuery = uow.Transactions
.Include(x => x.Family)
.Include(x => x.PayType)
.Include(x => x.CashBank)
.Where(x => paymentRegards.Contains(x.PayRegard))
.AsQueryable();

        if (request.FamilyId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(x => x.FamilyId == request.FamilyId.Value);
        }

        if (request.PayTypeId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(x => x.PayTypeId == request.PayTypeId.Value);
        }

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            paymentsQuery = paymentsQuery.Where(x => x.Family.Title.Contains(request.SearchText) || x.Date.Contains(request.SearchText));
        }

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate && fromDate.IsValidDate)
        {
            paymentsQuery = paymentsQuery.Where(x => x.Date.CompareTo(fromDate.Date) >= 0);
        }

        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate && toDate.IsValidDate)
        {
            paymentsQuery = paymentsQuery.Where(x => x.Date.CompareTo(toDate.Date) <= 0);
        }

        var totalCount = await paymentsQuery.CountAsync(ct);

        var payments = await paymentsQuery
            .OrderByDescending(f => f.Date)
            .ThenByDescending(f => f.MiladiDate)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Id,
                FamilyTitle = x.Family.Title,
                Price = x.BedPrice == 0 ? x.BesPrice : x.BedPrice,
                PayTypeTitle = x.PayType == null ? "آنلاین" : x.PayType.Title,
                x.TrackingCode,
                CashBankTitle = x.CashBank == null ? "نامشخص" : x.CashBank.Title,
                x.Description,
                x.CreatedById,
                x.CreationTime,
                x.MiladiDate
            }).ToListAsync(ct);

        var userIds = payments.Select(x => x.CreatedById)
                              .Distinct()
                              .ToList();

        var users = await uow.Users
            .Where(u => userIds.Contains(u.Id))
            .Select(x => new
            {
                x.Id,
                x.FirstName,
                x.LastName
            }).ToListAsync(ct);

        var result = payments.Select(x =>
        {
            var user = users.FirstOrDefault(u => u.Id == x.CreatedById);

            return new PayDto
            {
                Id = x.Id,
                Family = x.FamilyTitle,
                Price = x.Price,
                PayType = x.PayTypeTitle,
                TrackingCode = x.TrackingCode,
                FundAndBank = x.CashBankTitle,
                Desc = x.Description,
                CreatedBy = user == null
                    ? x.FamilyTitle
                    : $"{user.FirstName} {user.LastName}",
                CreationTime = x.CreationTime.ToShamsiWithTime(),
                DateTime = x.MiladiDate.ToShamsiWithTime()
            };
        }).ToList();

        return new PaginatedResultDto<PayDto>
        {
            Items = result,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
