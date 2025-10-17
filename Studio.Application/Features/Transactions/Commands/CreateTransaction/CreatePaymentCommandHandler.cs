using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Commands.CreatePayment;

public class CreatePaymentCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreatePaymentCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreatePaymentCommand request, CancellationToken ct)
    {
        if (!request.FamilyId.HasValue)
        {
            if (request.ProjectId.HasValue)
            {
                request.FamilyId = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Select(x => x.FamilyId)
                    .SingleAsync(ct);
            }
            else if (request.InvoiceId.HasValue)
            {
                request.FamilyId = await uow.Invoices
                    .Where(x => x.Id == request.InvoiceId)
                    .Select(x => x.FamilyId)
                    .SingleAsync(ct);
            }
            else
            {
                return Result<long>.Failed("برای دریافت هزینه باید خانواده یا پروژه مشخص باشد");
            }
        }
        var pay = new Transaction
        {
            FamilyId = request.FamilyId.Value,
            InvoiceId = request.InvoiceId,
            Date = DateTime.Now.ToShamsi(),
            MiladiDate = DateTime.UtcNow,
            PayTypeId = request.PayTypeId,
            TrackingCode = request.TrackingCode,
            Description = request.Desc,
            CashBankId = request.CashBankId,
            ProjectId = request.ProjectId,
            BedPrice = 0,
            BesPrice = request.Price
        };

        uow.Transactions.Add(pay);
        var result = await uow.SaveChangesAsync(ct);

        if (result.Success)
        {
            return Result<long>.Ok(pay.Id);
        }
        else
        {
            return result.Failed<long>();
        }
    }
}
