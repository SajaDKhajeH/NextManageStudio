using Studio.Domain.Entities;

namespace Studio.Application.Features.Users.Commands.DeleteUser;

public class DeleteUserCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteUserCommand, Result>
{
    public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken = default)
    {
        var user = await uow.Users.FindAsync(request.Id, cancellationToken);
        if (user == null)
        {
            return Result.Failed("کاربر با این شناسه یافت نشد!");
        }

        bool hasInvoice = await uow.Invoices.AnyAsync(x => x.CreatedById == request.Id, cancellationToken);
        if (hasInvoice)
        {
            return Result.Failed("فاکتورهایی وجود دارد که برای پرسنل شما هست اجازه حذف ندارید");
        }

        bool hasSchedule = await uow.Schedules
            .Where
                (x =>
                    x.PhotographerId == request.Id ||
                    x.DesignerId == request.Id |
                    x.SchedulerId == request.Id
                ).AnyAsync(cancellationToken);
        if (hasSchedule)
        {
            return Result.Failed("درخواست هایی وجود دارد که برای پرسنل شما هست اجازه حذف ندارید");
        }

        uow.Users.Remove(user);
        return await uow.SaveChangesAsync(cancellationToken);
    }
}
