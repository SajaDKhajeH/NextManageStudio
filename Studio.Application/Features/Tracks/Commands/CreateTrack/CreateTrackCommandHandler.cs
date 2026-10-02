using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Tracks.Commands.CreateTrack;

public class CreateTrackCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CreateTrackCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateTrackCommand request, CancellationToken ct)
    {
        if (!long.TryParse(request.familyId, out var familyId) || familyId <= 0)
            return Result<long>.Failed("شناسه خانواده معتبر نیست");
        if (!long.TryParse(request.caseType, out var typeId) || typeId <= 0)
            return Result<long>.Failed("نوع پیگیری معتبر نیست");

        var familyExists = await uow.Families.AnyAsync(x => x.Id == familyId, ct);
        if (!familyExists)
            return Result<long>.Failed("خانواده یافت نشد");

        var typeExists = await uow.Items.AnyAsync(x => x.Id == typeId && x.CategoryId == (short)Categories.TrackType, ct);
        if (!typeExists)
            return Result<long>.Failed("نوع پیگیری یافت نشد");

        var track = new Track
        {
            FamilyId = familyId,
            TypeId = typeId,
            IsCaseClosed = false
        };
        uow.Tracks.Add(track);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result<long>.Failed(saveResult.Message);

        return Result<long>.Ok(track.Id);
    }
}
