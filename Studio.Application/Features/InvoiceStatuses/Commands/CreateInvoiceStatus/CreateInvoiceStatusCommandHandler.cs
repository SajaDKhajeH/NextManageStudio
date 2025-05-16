using Studio.Domain.Entities.Invoices;

namespace Studio.Application.Features.InvoiceStatuses.Commands.CreateInvoiceStatus;

public class CreateInvoiceStatusCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateInvoiceStatusCommand, Result<int>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result<int>> Handle(CreateInvoiceStatusCommand request, CancellationToken cancellationToken)
    {
        var item = new InvoiceStatus
        {
            Title = request.Title,
            IsEditable = request.IsEditable,
            IsRemovable = request.IsRemovable,
            NotificationTemplate = request.NotificationTemplate,
            SendToFather = request.SendToFather,
            SendToMother = request.SendToMother,
            Priority = request.Priority,
            Active = request.Active
        };

        _uow.InvoiceStatuses.Add(item);

        var res = await _uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<int>();

        return Result<int>.Ok(item.Id);
    }
}
