using Studio.Shared.PG;

namespace Studio.Application.Common.Interfaces;

public interface IPaymentGateway
{
    Task<Result<PGResponseData>> BeginAsync(dynamic p);
    Task<Result<PGVerifyResponseData>> VerifyAsync(dynamic p);
}
