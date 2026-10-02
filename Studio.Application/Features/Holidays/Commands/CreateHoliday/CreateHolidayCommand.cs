using Studio.Domain.Entities;

namespace Studio.Application.Features.Holidays.Commands.CreateHoliday;

public record CreateHolidayCommand(string Date, string Description) : IRequest<Result<long>>;

public class CreateHolidayCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<CreateHolidayCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateHolidayCommand request, CancellationToken ct)
    {
        var duplicate = await uow.Holidays.AnyAsync(x => x.Date == request.Date, ct);
        if (duplicate)
        {
            return Result<long>.Failed("این تاریخ قبلا به عنوان تعطیلی ثبت شده است");
        }

        var holiday = new Holiday
        {
            Date = request.Date,
            Description = request.Description
        };

        uow.Holidays.Add(holiday);

        var res = await uow.SaveChangesAsync(ct);
        if (!res.Success)
            return res.Failed<long>();

        return Result<long>.Ok(holiday.Id);
    }
}
