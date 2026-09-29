using Studio.Domain.Entities.Tags;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Tags.TagGroups.Commands.CreateTagGroup;

public class CreateTagGroupCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<CreateTagGroupCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateTagGroupCommand request, CancellationToken ct)
    {
        var duplicateTitle = await uow.TagGroups
            .AnyAsync(x => x.Title == request.Title, ct);

        if (duplicateTitle)
            return Result<long>.Failed("این عنوان گروه تگ قبلاً ثبت شده است");

        var tagGroup = new TagGroup
        {
            Title = request.Title,
            Color = request.Color,
            Priority = request.Priority,
            TagGroupType = request.TagGroupType
        };

        uow.TagGroups.Add(tagGroup);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result<long>.Failed(saveResult.Message);

        return Result<long>.Ok(tagGroup.Id);
    }
}
