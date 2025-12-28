using Studio.Application.Common.Models.Payments;
using Studio.Shared.PG;

namespace Studio.Application.Common.Interfaces;

public interface IPaymentGateway
{
    Task<Result<PGResponseData>> BeginAsync(PGBeginRequest p, CancellationToken ct);
    Task<Result<PGVerifyResponseData>> VerifyAsync(PGVerifyRequest p, CancellationToken ct);
}
