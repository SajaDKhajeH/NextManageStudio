using Studio.Domain.Entities.Tags;

namespace Studio.Application.Features.Tags.Tags.Commands.CreateTag;

public class CreateTagCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<CreateTagCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateTagCommand request, CancellationToken ct)
    {
        var groupExists = await uow.TagGroups
            .AnyAsync(x => x.Id == request.GroupId, ct);

        if (!groupExists)
            return Result<long>.Failed("گروه تگ یافت نشد");

        var duplicateTitle = await uow.Tags
            .AnyAsync(x => x.Title == request.Title && x.GroupId == request.GroupId, ct);

        if (duplicateTitle)
            return Result<long>.Failed("این عنوان تگ در این گروه قبلاً ثبت شده است");

        var tag = new Tag
        {
            Title = request.Title,
            Priority = request.Priority,
            GroupId = request.GroupId
        };

        uow.Tags.Add(tag);

        var saveResult = await uow.SaveChangesAsync(ct);
        if (!saveResult.Success)
            return Result<long>.Failed(saveResult.Message);

        return Result<long>.Ok(tag.Id);
    }
}
