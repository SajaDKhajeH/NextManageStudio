namespace Studio.Application.Features.NotificationTemplates.Commands.UpdateTemplate;

public class UpdateTemplateCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<UpdateTemplateCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UpdateTemplateCommand request, CancellationToken cancellationToken)
    {
        var tmp = await uow.NotificationTemplates
            .Include(x => x.Users)
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (tmp == null)
        {
            return Result<long>.Failed("Template not found.");
        }
        if (!string.IsNullOrEmpty(request.Title))
            tmp.Title = request.Title;
        tmp.TemplateText = request.NotificationTemplate;
        tmp.SendDaysToEvent = request.SendDaysToEvent;
        tmp.SendToFather = request.SendToFather;
        tmp.SendHoursToEvent = request.SendHoursToEvent;
        tmp.SendToMother = request.SendToMother;
        tmp.Active = request.Active;

        if (request.Users != null && request.Users.Any())
        {
            tmp.Users = uow.Users
                .Where(x => request.Users.Contains(x.Id))
                .Select(x => x)
                .ToList();
        }

        uow.NotificationTemplates.Update(tmp);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<long>.Failed(result.Message);
        }
        return Result<long>.Ok(tmp.Id);
    }
}
