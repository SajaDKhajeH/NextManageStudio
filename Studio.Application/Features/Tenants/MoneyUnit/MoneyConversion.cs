using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Tenants.MoneyUnit;

/// <summary>Shows what <see cref="ConvertMoneyCommand"/> would convert; changes nothing. Counts only: a platform admin does not see a studio's amounts.</summary>
public record GetMoneyConversionQuery(int TenantId, bool IsToman) : IRequest<Result<MoneyConversionDto>>;

public class GetMoneyConversionQueryHandler(IStudioUnitOfWork uow, MoneyUnitChanges money)
    : IRequestHandler<GetMoneyConversionQuery, Result<MoneyConversionDto>>
{
    public async Task<Result<MoneyConversionDto>> Handle(GetMoneyConversionQuery request, CancellationToken ct)
        => await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct)
            ? await money.PreviewAsync(request.TenantId, request.IsToman, ct)
            : Result<MoneyConversionDto>.NotFound("مشتری یافت نشد");
}

/// <summary>Converts every recorded amount of a studio to the given unit, all of it or nothing.</summary>
/// <param name="AdminUserName">Filled by the API from the token.</param>
public record ConvertMoneyCommand(int TenantId, bool IsToman, string AdminUserName = null) : IRequest<Result<MoneyConversionDto>>;

public class ConvertMoneyCommandHandler(IStudioUnitOfWork uow, MoneyUnitChanges money, ILogger<ConvertMoneyCommandHandler> logger)
    : IRequestHandler<ConvertMoneyCommand, Result<MoneyConversionDto>>
{
    public async Task<Result<MoneyConversionDto>> Handle(ConvertMoneyCommand request, CancellationToken cancellationToken)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, cancellationToken))
            return Result<MoneyConversionDto>.NotFound("مشتری یافت نشد");

        var result = await uow.ExecuteInTransactionAsync(async ct =>
        {
            var converted = await money.ConvertAsync(request.TenantId, request.IsToman, request.AdminUserName, ct);
            if (!converted.Success)
                return converted;
            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? converted : saved.Failed<MoneyConversionDto>();
        }, cancellationToken);

        if (result.Success)
        {
            money.RefreshAlerts(request.TenantId);
            logger.LogWarning("Amounts of tenant {TenantId} were converted to {Unit} by {Admin}",
                request.TenantId, request.IsToman ? "toman" : "rial", request.AdminUserName);
        }
        return result;
    }
}
