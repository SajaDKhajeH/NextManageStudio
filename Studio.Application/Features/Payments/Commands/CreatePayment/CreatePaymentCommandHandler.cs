using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Payments.Commands.CreatePayment;

public class CreatePaymentCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreatePaymentCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        if (!request.FamilyId.HasValue)
        {
            if (request.ProjectId.HasValue)
            {
                request.FamilyId = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Select(x => x.FamilyId)
                    .SingleAsync(cancellationToken);
            }
            else
            {
                return Result<Guid>.Failed("برای دریافت بیعانه باید خانواده یا پروژه مشخص باشد");
            }
        }
        var pay = new Pay
        {
            FamilyId = request.FamilyId.Value,
            Date = DateTime.Now.ToShamsi(),
            MiladiDate = DateTime.Now,
            PayTypeId = request.PayTypeId,
            TrackingCode = request.TrackingCode,
            Description = request.Desc,
            CashBankId = request.CashBankId,
            ProjectId = request.ProjectId,
            BedPrice = 0,
            BesPrice = request.Price
        };

        uow.Payments.Add(pay);
        var result = await uow.SaveChangesAsync(cancellationToken);

        if (result.Success)
        {
            //TODO::
            //      IF @PaidType NOT IN(986,985)
            //begin
            //          EXEC[dbo].[usp_SendSMS_WhenPaid] @RersultId
            //      end
            return Result<Guid>.Ok(pay.Id);
        }
        else
        {
            return result.Failed<Guid>();
        }
    }
}
