namespace Studio.Application.Features.Projects.Commands.DeleteProject;

public class DeleteProjectCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteProjectCommand, Result>
{
    public async Task<Result> Handle(DeleteProjectCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects.FindAsync(request.Id, cancellationToken);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد!");
        }

        //bool hasInvoice = await uow.InvoiceDetails.AnyAsync(x => x.ProductId == request.ProductId, cancellationToken);
        //if (hasInvoice)
        //{
        //    return Result.Failed("برای این کالا فاکتور ثبت شده است اجازه حذف وجود ندارد");
        //}

        uow.Projects.Remove(project);

        var result = await uow.SaveChangesAsync(cancellationToken);
        return result;
    }
}
