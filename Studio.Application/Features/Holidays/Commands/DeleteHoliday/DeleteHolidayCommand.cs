namespace Studio.Application.Features.Holidays.Commands.DeleteHoliday;

public record DeleteHolidayCommand(long Id) : IRequest<Result>;

public class DeleteHolidayCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteHolidayCommand, Result>
{
    public async Task<Result> Handle(DeleteHolidayCommand request, CancellationToken ct)
    {
        var holiday = await uow.Holidays.FindAsync(request.Id, ct);
        if (holiday == null)
        {
            return Result.Failed("تعطیلی با این شناسه یافت نشد!");
        }

        uow.Holidays.Remove(holiday);
        return await uow.SaveChangesAsync(ct);
    }
}
