namespace Studio.Application.Features.Users.Commands.DeleteUser;

public class DeleteUserCommandHandler(IStudioUnitOfWork uow, StaffManagement.IStaffManagementGuard guard)
    : IRequestHandler<DeleteUserCommand, Result>
{
    public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await uow.Users.FindAsync(request.Id, cancellationToken);
        if (user == null)
        {
            return Result.NotFound("کاربر با این شناسه یافت نشد!");
        }

        // SEC-A03: never yourself, Admin/Secretary only by an Admin, never the last active Admin.
        var allowed = await guard.CanRemoveUserAsync(request.Id, cancellationToken);
        if (!allowed.Success)
            return allowed;

        bool hasInvoice = await uow.Invoices.AnyAsync(x => x.CreatedById == request.Id, cancellationToken);
        if (hasInvoice)
        {
            return Result.Failed("فاکتورهایی وجود دارد که برای پرسنل شما هست اجازه حذف ندارید");
        }

        bool hasSchedule = await uow.Schedules
            .Where
                (x =>
                    x.SchedulerId == request.Id
                ).AnyAsync(cancellationToken);
        if (hasSchedule)
        {
            return Result.Failed("نوبت هایی وجود دارد که برای پرسنل شما هست اجازه حذف ندارید");
        }

        // A deleted person disappears from names; execution history must keep naming who did the work.
        if (await uow.ExecutionActivityPerformers.AnyAsync(x => x.UserId == request.Id, cancellationToken)
            || await uow.ExecutionAssignments.AnyAsync(x => x.UserId == request.Id, cancellationToken))
        {
            return Result.Failed("برای این پرسنل مسئولیت اجرایی ثبت شده است؛ به‌جای حذف، او را غیرفعال کنید");
        }

        uow.Users.Remove(user);
        return await uow.SaveChangesAsync(cancellationToken);
    }
}
