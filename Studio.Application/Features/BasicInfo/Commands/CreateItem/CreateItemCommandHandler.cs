using Studio.Domain.Entities;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateItemCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        var duplicateTitle = await uow.Items.Where
            (x =>
                x.Title == request.Title &&
                x.CategoryId == request.CategoryId
            ).AnyAsync(cancellationToken);
        if (duplicateTitle)
        {
            return Result<Guid>.Failed("این نام قبلا ثبت شده است");
        }

        if (request.Priority > 0)
        {
            var duplicatePriority = await uow.Items.Where
                (x =>
                    x.Priority == request.Priority &&
                    x.CategoryId == request.CategoryId
                ).AnyAsync(cancellationToken);
            if (duplicatePriority)
            {
                return Result<Guid>.Failed("برای این نوع قبلا این اولویت را ثبت کردید");
            }
        }

        var item = new Item
        {
            Title = request.Title,
            CategoryId = request.CategoryId,
            Active = request.Active,
            Priority = request.Priority
        };

        uow.Items.Add(item);

        var res = await uow.SaveChangesAsync(cancellationToken);

        if (!res.Success)
            return res.Failed<Guid>();

        return Result<Guid>.Ok(item.Id);
    }
}